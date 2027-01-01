import time
import unittest
from types import SimpleNamespace
from unittest.mock import AsyncMock, MagicMock
from urllib.parse import parse_qs, urlsplit

import discord
from aiohttp import web
from aiohttp.test_utils import make_mocked_request

from bot import Connected, API, VerificationPanel

CONFIG = dict(PUBLIC_URL="https://bot.example", DISCORD_TOKEN="dummy",
              DISCORD_CLIENT_SECRET="dummy", GUILD_ID="1", STAFF_ROLE_ID="2",
              TESTER_ROLE_ID="3", USER_ROLE_ID="4", WELCOME_CHANNEL_ID="5", TICKET_CATEGORY_ID="6")


def response(data):
    r = MagicMock()
    r.__aenter__.return_value = r
    r.json = AsyncMock(return_value=data)
    return r


class BotTests(unittest.IsolatedAsyncioTestCase):
    def setUp(self):
        self.c = Connected(CONFIG)
        self.c.session = MagicMock()
        self.guild = MagicMock()
        self.c.guild = MagicMock(return_value=self.guild)
        self.c.is_ready = lambda: True
        self.user = MagicMock(id=12, pending=False, bot=False, roles=[])
        self.user.add_roles = AsyncMock()
        self.user.remove_roles = AsyncMock()
        self.guild.fetch_member = AsyncMock(return_value=self.user)
        role = self.guild.get_role.return_value
        role.permissions = discord.Permissions.none()
        self.interaction = SimpleNamespace(guild=self.guild, user=self.user, response=AsyncMock(),
                                           followup=AsyncMock(), command=SimpleNamespace(name="bug"))

    async def test_deadline(self):
        from datetime import datetime, timezone
        now = int(time.time())
        self.c.enforce_from = now - 3600
        self.c.verified, self.c.member_role, self.c.unverified, self.c.quarantine = 20, 21, 22, 23
        joined = lambda age: datetime.fromtimestamp(now - age, timezone.utc)
        self.assertFalse(self.c.due(joined(1799), set(), now))
        self.assertTrue(self.c.due(joined(1800), set(), now))
        self.assertFalse(self.c.due(joined(3601), set(), now))
        for exempt in (20, 21, 23, self.c.staff):
            self.assertFalse(self.c.due(joined(1800), {exempt}, now))
        self.user.joined_at = joined(1801)
        self.user.guild_permissions.administrator = False
        self.user.guild = self.guild
        self.user.get_role.side_effect = {22: "unverified"}.get
        self.c.is_ready = lambda: True
        self.c.application_info = AsyncMock()
        row = dict(user={"id": "12"}, joined_at=self.user.joined_at.isoformat(), roles=["22"])
        self.c.http.get_members = AsyncMock(return_value=[row])
        self.user.roles = [SimpleNamespace(id=20)]
        await self.c.deadlines()
        self.user.add_roles.assert_not_awaited()
        self.user.roles = [SimpleNamespace(id=22)]
        await self.c.deadlines()
        self.user.add_roles.assert_awaited_once_with(self.guild.get_role(23), reason="Ryven verification deadline expired (30 minutes)")
        self.user.remove_roles.assert_awaited_once_with("unverified", reason="Preserve quarantine channel restrictions")
        self.assertTrue(self.c.monitoring)

    async def test_commands(self):
        commands = self.c.tree.get_commands(guild=self.c.server)
        self.assertEqual({c.name for c in commands}, set("help status version stats download verify tester close bug support".split()))
        await self.c.tree.get_command("download", guild=self.c.server)._do_call(self.interaction, {})
        self.assertIn("/releases/latest", self.interaction.response.send_message.await_args.args[0])

    async def test_help(self):
        self.assertEqual(self.c.activity.name, "/help | Ryven")
        self.user.get_role.return_value = None
        await self.c.help(self.interaction)
        reply = self.interaction.response.send_message.await_args
        self.assertTrue(reply.kwargs["ephemeral"])
        self.assertIn("/download", reply.args[0])
        self.assertNotIn("/tester", reply.args[0])

    async def test_oauth(self):
        bad = await self.c.begin(make_mocked_request("POST", "/join"))
        self.assertEqual(bad.status, 403)
        with self.assertRaises(web.HTTPSeeOther) as result:
            await self.c.begin(make_mocked_request("POST", "/join", headers={"Origin": self.c.origin}))
        params = parse_qs(urlsplit(result.exception.location).query)
        state = params["state"][0]
        self.assertEqual(params["scope"], ["identify guilds.join"])
        self.assertTrue(result.exception.cookies["__Host-ryven"]["secure"])
        path = "/callback?code=test&state=" + state
        bad = await self.c.callback(make_mocked_request("GET", path))
        self.assertEqual(bad.status, 400)
        self.c.session.post.side_effect = [response({"access_token": "test-access"}), response({})]
        self.c.session.get.return_value = response({"id": "12"})
        self.c.session.put.return_value = response({})
        req = make_mocked_request("GET", path, headers={"Cookie": "__Host-ryven=" + state})
        self.assertEqual((await self.c.callback(req)).status, 200)
        self.assertEqual((await self.c.callback(req)).status, 400)
        self.c.session.put.assert_called_once_with(API + "/guilds/1/members/12",
            headers={"Authorization": "Bot dummy"}, json={"access_token": "test-access"})
        self.assertTrue(self.c.session.post.call_args.args[0].endswith("/token/revoke"))
        self.user.add_roles.assert_not_awaited()

    async def test_cancel_and_expiry(self):
        for ttl, code in [(30, 200), (-1, 400)]:
            self.c.states["abc"] = time.monotonic() + ttl
            req = make_mocked_request("GET", "/callback?state=abc&error=access_denied", headers={"Cookie": "__Host-ryven=abc"})
            self.assertEqual((await self.c.callback(req)).status, code)
        self.c.session.post.assert_not_called()

    async def test_screening_and_welcome(self):
        welcome = MagicMock(spec=discord.TextChannel)
        self.guild.get_channel.return_value = welcome
        self.user.pending = True
        self.assertIn("/verify", await self.c.assign(self.guild, 12))
        self.user.add_roles.assert_not_awaited()
        self.user.pending = False
        self.user.get_role.return_value = None
        await self.c.assign(self.guild, 12)
        self.user.get_role.return_value = self.guild.get_role.return_value
        await self.c.assign(self.guild, 12)
        self.guild.fetch_member.assert_awaited_with(self.interaction.user.id)
        self.user.add_roles.assert_awaited_once_with(self.guild.get_role(self.c.user_role), reason="Ryven Discord verification")
        welcome.send.assert_awaited_once()
        self.user.add_roles.assert_awaited_once()

    async def test_panel(self):
        panel = VerificationPanel()
        self.assertTrue(panel.is_persistent())
        i = self.interaction
        i.guild_id, i.client, i.edit_original_response = 1, self.c, AsyncMock()
        self.c.assign = AsyncMock(return_value="Welcome")
        await panel.children[0].callback(i)
        args = i.response.send_message.await_args.kwargs
        self.assertTrue(args["ephemeral"])
        quiz = args["view"]
        await quiz.choice.callback(i)
        self.c.assign.assert_not_awaited()
        await self.c.verify(i)
        quiz = i.response.send_message.await_args.kwargs["view"]
        quiz.choice._values = [quiz.answer]
        await quiz.choice.callback(i)
        self.c.assign.assert_awaited_once_with(self.guild, 12)

    async def test_gate_roles(self):
        self.c.member_role, self.c.verified, self.c.unverified, self.c.quarantine = 11, 12, 13, 14
        roles = {i: MagicMock(id=i, permissions=discord.Permissions.none()) for i in (4,11,12,13,14)}
        self.guild.get_role.side_effect = roles.get
        self.user.get_role.side_effect = {14: roles[14]}.get
        await self.c.assign(self.guild, 12)
        self.user.add_roles.assert_not_awaited()
        self.user.get_role.side_effect = {13: roles[13]}.get
        roles[11].is_assignable.return_value = False
        with self.assertRaises(RuntimeError):
            await self.c.assign(self.guild, 12)
        self.user.add_roles.assert_not_awaited()
        roles[11].is_assignable.return_value = True
        await self.c.assign(self.guild, 12)
        self.user.add_roles.assert_awaited_once_with(roles[4], roles[12], roles[11], reason="Ryven Discord verification")
        self.user.remove_roles.assert_awaited_once_with(roles[13], reason="Completed Ryven verification")

    async def test_tester(self):
        self.user.get_role.return_value = None
        await self.c.manage_tester(self.interaction, self.user, True)
        self.user.add_roles.assert_not_awaited()
        self.user.get_role.return_value = True
        await self.c.manage_tester(self.interaction, self.user, True)
        await self.c.manage_tester(self.interaction, self.user, False)
        self.user.add_roles.assert_awaited_once()
        self.user.remove_roles.assert_awaited_once()
        self.user.get_role.return_value = None
        self.guild.get_role.return_value.permissions.administrator = True
        with self.assertRaises(RuntimeError):
            await self.c.assign(self.guild, 12)

    async def test_private_ticket(self):
        category = MagicMock(spec=discord.CategoryChannel)
        category.text_channels = []
        self.guild.get_channel.return_value = category
        channel = MagicMock(spec=discord.TextChannel)
        channel.name = "bug-12"
        channel.category_id = 6
        channel.topic = "ryven:12"
        channel.permissions_for.return_value.view_channel = False
        self.guild.create_text_channel = AsyncMock(return_value=channel)
        await self.c.ticket(self.interaction, "First report")
        perms = self.guild.create_text_channel.await_args.kwargs["overwrites"]
        self.assertFalse(perms[self.guild.default_role].view_channel)
        self.assertTrue(perms[self.user].view_channel)
        self.assertTrue(perms[self.guild.get_role.return_value].view_channel)
        category.text_channels = [channel]
        await self.c.ticket(self.interaction, "Second report")
        channel.permissions_for.return_value.view_channel = True
        with self.assertRaises(RuntimeError):
            await self.c.ticket(self.interaction, "Reject public ticket")
        self.assertEqual(channel.send.await_count, 2)
        self.guild.create_text_channel.assert_awaited_once()
        self.interaction.channel = channel
        channel.overwrites = perms
        self.user.get_role.return_value = None
        await self.c.close_ticket(self.interaction)
        channel.edit.assert_not_awaited()
        self.user.get_role.return_value = True
        await self.c.close_ticket(self.interaction)
        self.assertNotIn(self.user, channel.edit.await_args.kwargs["overwrites"])

    async def test_release_cache(self):
        release = {"assets": [{"name": "Ryven.exe", "download_count": 9}, {"name": "test.zip", "download_count": 4}]}
        self.c.session.get.side_effect = [response({"tag_name": "v2.0.0"}), response([release] * 100), response([release])]
        self.assertEqual(await self.c.releases(), ("v2.0.0", 909))
        await self.c.version(self.interaction)
        self.c.fetch_guild = AsyncMock(return_value=SimpleNamespace(approximate_member_count=100))
        await self.c.stats(self.interaction)
        await self.c.status(self.interaction)
        self.assertEqual(self.c.session.get.call_count, 3)


class InviteTests(unittest.IsolatedAsyncioTestCase):
    async def test_invite_only(self):
        from aiohttp.test_utils import TestClient, TestServer
        from bot import invite_only
        async with TestClient(TestServer(invite_only())) as browser:
            self.assertFalse((await (await browser.get("/health")).json())["ready"])
            for path in ("/", "/join"):
                self.assertIn("discord.gg/raJBnFbeqf", await (await browser.get(path)).text())
            self.assertEqual((await browser.post("/join")).status, 405)
            self.assertEqual((await browser.get("/callback")).status, 404)

class StartupTests(unittest.IsolatedAsyncioTestCase):
    async def test_bot_can_start_before_oauth_and_wait_for_install(self):
        client = Connected(dict(PUBLIC_URL="https://bot.example", DISCORD_TOKEN="fake",
                                GUILD_ID=1, STAFF_ROLE_ID=2, TESTER_ROLE_ID=3))
        client.tree.sync = AsyncMock()
        client.guild = MagicMock(return_value=None)
        client.is_ready = lambda: True
        await client.on_ready()
        client.tree.sync.assert_not_awaited()
        self.assertIn("discord.gg", (await client.join(None)).text)
        client.guild.return_value = client.server
        await client.on_guild_join(client.server)
        await client.on_ready()
        client.tree.sync.assert_awaited_once_with(guild=client.server)
        self.assertEqual({c.name for c in client.tree.get_commands(guild=client.server)},
                         {"help", "version", "download", "stats", "status"})
        self.assertIn('"ready": true', (await client.health(None)).text)
