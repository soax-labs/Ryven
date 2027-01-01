"""Ryven Connected. One Discord guild and one HTTPS origin per deployment."""
import asyncio
import logging
import os
import secrets
import time
from urllib.parse import urlencode, urlsplit

import aiohttp
from aiohttp import web
import discord
from discord import app_commands
from discord.ext import tasks

REPO = "https://github.com/soax-labs/Ryven"
API = "https://discord.com/api/v10"
RELEASES = "https://api.github.com/repos/soax-labs/Ryven/releases"
log = logging.getLogger("ryven")


def page(message, status=200, form=False):
    action = ('<form method="post"><button>Join Ryven with Discord</button></form>' if form else '')
    return web.Response(status=status, content_type="text/html", headers={
        "Cache-Control": "no-store", "Referrer-Policy": "no-referrer",
        "Content-Security-Policy": "default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'; form-action 'self' https://discord.com"
    }, text=f"""<!doctype html><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>Ryven · Discord</title><style>body{{background:#10101b;color:#faf8ff;font:18px/1.55 system-ui;
margin:14vh auto;padding:24px;max-width:500px}}h1{{color:#c9adff}}button{{font:inherit;background:#c9adff;
color:#150930;border:none;padding:12px 20px;border-radius:12px;cursor:pointer}}</style>
<h1>Ryven · Discord</h1><p>{message}</p>{action}""")


class VerificationPanel(discord.ui.View):
    def __init__(self):
        super().__init__(timeout=None)

    @discord.ui.button(label="Verify", emoji="✅", style=discord.ButtonStyle.success,
                       custom_id="ryven:verify:v1")
    async def start(self, interaction, button):
        await interaction.client.verify(interaction)


class Question(discord.ui.View):
    def __init__(self, uid):
        super().__init__(timeout=120)
        self.uid = uid
        a, b = (secrets.randbelow(9) + 2 for _ in range(2))
        self.answer = str(a + b)
        self.prompt = f"**What is {a} + {b}?**\nChoose one answer within two minutes. Only you can see this."
        options = [a + b - 1, a + b, a + b + 2]
        secrets.SystemRandom().shuffle(options)
        self.choice.options = [discord.SelectOption(label=str(n)) for n in options]

    @discord.ui.select(placeholder="Choose your answer")
    async def choice(self, interaction, select):
        if interaction.user.id != self.uid or interaction.guild_id != interaction.client.server.id:
            return await interaction.response.send_message("Start your own verification.", ephemeral=True)
        self.stop()
        if select.values != [self.answer]:
            return await interaction.response.edit_message(content="Try again by pressing Verify.", view=None)
        await interaction.response.defer()
        try:
            result = await interaction.client.assign(interaction.guild, self.uid)
        except (discord.HTTPException, RuntimeError) as exc:
            log.warning("Verification failed (%s)", type(exc).__name__)
            result = "I couldn’t apply the roles. Ask staff to check the Ryven bot’s role order."
        await interaction.edit_original_response(content=result, view=None)


class Connected(discord.Client):
    def __init__(self, env):
        intents = discord.Intents.none()
        intents.guilds = True
        super().__init__(intents=intents, activity=discord.Game("/help | Ryven"),
                         allowed_mentions=discord.AllowedMentions.none())
        self.origin = env["PUBLIC_URL"].rstrip("/")
        url = urlsplit(self.origin)
        if url.scheme != "https" or not url.hostname or url.username or url.path or url.query or url.fragment:
            raise ValueError("PUBLIC_URL must be an HTTPS origin")
        self.token = env["DISCORD_TOKEN"]
        self.secret = env.get("DISCORD_CLIENT_SECRET")
        self.expected_id = int(env.get("DISCORD_APPLICATION_ID") or 0)
        self.server = discord.Object(id=int(env["GUILD_ID"]))
        self.member_role = int(env.get("MEMBER_ROLE_ID") or 0)
        self.verified = int(env.get("VERIFIED_ROLE_ID") or 0)
        self.unverified = int(env.get("UNVERIFIED_ROLE_ID") or 0)
        self.quarantine = int(env.get("QUARANTINE_ROLE_ID") or 0)
        self.staff = int(env.get("STAFF_ROLE_ID") or 0)
        self.user_role = int(env.get("USER_ROLE_ID") or 0)
        self.tester = int(env.get("TESTER_ROLE_ID") or 0)
        self.welcome = int(env.get("WELCOME_CHANNEL_ID") or 0)
        self.category = int(env.get("TICKET_CATEGORY_ID") or 0)
        roles = [r for r in (self.staff, self.user_role, self.tester, self.server.id, self.member_role, self.verified, self.unverified, self.quarantine) if r]
        if len(set(roles)) != len(roles):
            raise ValueError("Use distinct roles and never use @everyone")
        self.monitoring = False
        self.enforce_from = int(env.get("QUARANTINE_FROM") or 0)
        if self.enforce_from and not all((self.member_role, self.verified, self.unverified, self.quarantine, self.staff)):
            raise ValueError("Missing roles for verification deadlines")
        self.synced = False
        self.states = {}
        self.lock = asyncio.Lock()
        self.stats_lock = asyncio.Lock()
        self.cache_until = 0
        self.tree = app_commands.CommandTree(self)
        self.tree.on_error = self.command_error
        for name, description, callback in [
            ("help", "Show available Ryven commands", self.help),
            ("verify", "Accept the server rules, then get the Ryven User role", self.verify),
            ("tester", "Staff only · grant or remove the tester role", self.manage_tester),
            ("bug", "Report a bug in a private channel with Ryven staff", self.ticket),
            ("support", "Open a private help channel with Ryven staff", self.ticket),
            ("close", "Staff only · archive this ticket and remove requester access", self.close_ticket),
            ("stats", "Server membership and Windows release asset downloads", self.stats),
            ("version", "Latest published Ryven version", self.version),
            ("download", "Get the latest official Windows release", self.download),
            ("status", "Check the Discord bot and GitHub release service", self.status),
        ]:
            if name == "verify" and not self.user_role:
                continue
            if name == "tester" and not (self.staff and self.tester and self.user_role):
                continue
            if name in {"bug", "support", "close"} and not (self.staff and self.category):
                continue
            self.tree.command(name=name, description=description, guild=self.server)(callback)

    async def setup_hook(self):
        if self.expected_id and self.application_id != self.expected_id:
            raise discord.LoginFailure("Application ID mismatch")
        self.add_view(VerificationPanel())
        self.session = aiohttp.ClientSession(timeout=aiohttp.ClientTimeout(total=15))
        app = web.Application(client_max_size=1024)
        app.router.add_get("/", self.join)
        app.router.add_get("/health", self.health)
        app.router.add_get("/join", self.join)
        app.router.add_post("/join", self.begin)
        app.router.add_get("/callback", self.callback)
        self.runner = web.AppRunner(app, access_log=None)
        await self.runner.setup()
        await web.TCPSite(self.runner, "0.0.0.0", int(os.getenv("PORT", "8080"))).start()

    async def on_ready(self):
        if self.guild() and not self.synced:
            await self.tree.sync(guild=self.server)
            self.synced = True
        if self.enforce_from and not self.deadlines.is_running():
            self.deadlines.start()

    async def on_guild_join(self, guild):
        if guild.id == self.server.id:
            self.synced = False
            await self.on_ready()

    async def close(self):
        self.deadlines.cancel()
        if hasattr(self, "runner"):
            await self.runner.cleanup()
        if hasattr(self, "session"):
            await self.session.close()
        await super().close()

    def guild(self):
        return self.get_guild(self.server.id)

    async def health(self, request):
        return web.json_response({"ready": bool(self.is_ready() and self.guild() and self.synced),
                                  "quarantine_monitor": self.monitoring and self.deadlines.is_running(),
                                  "online": self.is_ready(), "installed": bool(self.guild()),
                                  "linking": bool(self.secret and self.user_role)})

    async def join(self, request):
        if not (self.secret and self.user_role and self.synced and self.guild()):
            return await invite(request)
        return page("Authorize Discord to share your account ID and add you to the Ryven server. "
                    "Finish verification in Discord to receive your roles and a public welcome. "
                    "Ryven doesn’t save your Discord tokens. Joining is optional. Close this tab to skip.", form=True)

    async def begin(self, request):
        if not self.secret or not self.user_role:
            return await invite(request)
        if request.headers.get("Origin") != self.origin:
            return page("Open /join and try again.", 403)
        if not self.is_ready() or not self.guild():
            return page("The bot is reconnecting. Try again soon.", 503)
        now = time.monotonic()
        self.states = {k: v for k, v in self.states.items() if v > now}
        if len(self.states) >= 2048:
            return page("Please try again later.", 429)
        state = secrets.token_urlsafe(32)
        self.states[state] = now + 300
        params = urlencode(dict(client_id=self.application_id, redirect_uri=self.origin + "/callback",
                                response_type="code", scope="identify guilds.join", state=state, prompt="consent"))
        response = web.HTTPSeeOther("https://discord.com/oauth2/authorize?" + params)
        response.set_cookie("__Host-ryven", state, secure=True, httponly=True, samesite="Lax", max_age=300, path="/")
        response.headers["Cache-Control"] = "no-store"
        raise response

    async def callback(self, request):
        state = request.query.get("state", "")
        if (not state or state != request.cookies.get("__Host-ryven")
                or self.states.pop(state, 0) <= time.monotonic()):
            return page("This link expired. Start again from /join.", 400)
        if "error" in request.query or not request.query.get("code"):
            return page("Authorization canceled. You can close this tab.")
        token = None
        headers = {"Authorization": aiohttp.encode_basic_auth(str(self.application_id), self.secret)}
        try:
            async with self.session.post(API + "/oauth2/token", headers=headers, data={
                "grant_type": "authorization_code", "code": request.query["code"],
                "redirect_uri": self.origin + "/callback"}) as r:
                r.raise_for_status()
                token = (await r.json())["access_token"]
            async with self.session.get(API + "/users/@me", headers={"Authorization": "Bearer " + token}) as r:
                r.raise_for_status()
                uid = int((await r.json())["id"])
            async with self.session.put(f"{API}/guilds/{self.server.id}/members/{uid}",
                    headers={"Authorization": "Bot " + self.token}, json={"access_token": token}) as r:
                r.raise_for_status()
            return page("You joined Ryven. Open #verify in Discord and press Verify. You can close this tab.")
        except (aiohttp.ClientError, asyncio.TimeoutError, discord.DiscordException, RuntimeError, KeyError, ValueError) as exc:
            log.warning("Join failed (%s, HTTP %s)", type(exc).__name__, getattr(exc, "status", "-"))
            return page("Couldn’t finish the connection. If you joined, accept the rules and run /verify. Otherwise retry /join.", 502)
        finally:
            if token:
                try:
                    async with self.session.post(API + "/oauth2/token/revoke", headers=headers, data={"token": token}) as r:
                        r.raise_for_status()
                except (aiohttp.ClientError, asyncio.TimeoutError):
                    log.warning("Discord token revocation failed")

    def role(self, guild, role_id):
        role = guild.get_role(role_id)
        if not role or not role.is_assignable() or any((
            role.permissions.administrator, role.permissions.manage_roles,
            role.permissions.manage_guild, role.permissions.manage_channels,
            role.permissions.ban_members, role.permissions.kick_members, role.permissions.manage_webhooks,
        )):
            raise RuntimeError("Check role permissions and order")
        return role

    def due(self, joined, roles, now):
        return (self.enforce_from > 0 and joined is not None
                and self.enforce_from <= joined.timestamp() <= now - 1800
                and not roles.intersection((self.verified, self.member_role, self.staff))
                and (self.quarantine not in roles or self.unverified in roles))

    async def enforce_deadline(self, member):
        # Check the fresh member under the same lock used by /verify.
        if (member.bot or member.id == member.guild.owner_id or member.guild_permissions.administrator
                or not self.due(member.joined_at, {r.id for r in member.roles}, time.time())):
            return False
        if not member.get_role(self.quarantine):
            await member.add_roles(self.role(member.guild, self.quarantine),
                                   reason="Ryven verification deadline expired (30 minutes)")
        unverified = member.get_role(self.unverified)
        if unverified:
            await member.remove_roles(unverified, reason="Preserve quarantine channel restrictions")
        return True

    @tasks.loop(seconds=30)
    async def deadlines(self):
        guild = self.guild()
        if not guild or not self.is_ready():
            return
        try:
            if not self.monitoring:
                flags = (await self.application_info()).flags
                if not (flags.gateway_guild_members or flags.gateway_guild_members_limited):
                    return
            # Discord's join timestamp survives restarts and resets when someone rejoins.
            after = None
            while True:
                batch = await self.http.get_members(guild.id, 1000, after)
                for row in batch:
                    if row["user"].get("bot") or not self.due(
                            discord.utils.parse_time(row.get("joined_at")), set(map(int, row["roles"])), time.time()):
                        continue
                    async with self.lock:
                        try:
                            member = await guild.fetch_member(int(row["user"]["id"]))
                            await self.enforce_deadline(member)
                        except discord.NotFound:
                            continue
                        except (discord.HTTPException, RuntimeError) as exc:
                            log.warning("Quarantine failed (%s)", type(exc).__name__)
                if len(batch) < 1000:
                    break
                after = int(batch[-1]["user"]["id"])
            self.monitoring = True
        except (discord.HTTPException, asyncio.TimeoutError, aiohttp.ClientError) as exc:
            self.monitoring = False
            log.warning("Member check unavailable (%s)", type(exc).__name__)

    async def assign(self, guild, uid):
        if not guild:
            raise RuntimeError("Guild unavailable")
        async with self.lock:
            member = await guild.fetch_member(uid)
            if self.monitoring and await self.enforce_deadline(member):
                return "The 30-minute verification period ended. Please contact staff in #quarantine."
            if member.pending:
                return "You joined Ryven. Accept the server rules in Discord, then run /verify."
            if member.bot or (self.quarantine and member.get_role(self.quarantine)):
                return "Verification is unavailable for this account. Please contact staff."
            missing = [self.role(guild, rid) for rid in (self.user_role, self.verified, self.member_role)
                       if rid and not member.get_role(rid)]
            unverified = member.get_role(self.unverified) if self.unverified else None
            if missing:
                await member.add_roles(*missing, reason="Ryven Discord verification")
            if unverified:
                await member.remove_roles(unverified, reason="Completed Ryven verification")
            if not missing:
                return "Your Ryven roles are already active."
            channel = guild.get_channel(self.welcome)
            if isinstance(channel, discord.TextChannel):
                try:
                    await channel.send(f"Welcome {member.mention}! Try /download for Ryven.")
                except discord.HTTPException:
                    log.warning("Could not post welcome")
            return "Welcome to Ryven! Your Ryven User role is active."

    async def command_error(self, interaction, error):
        log.warning("Command failed (%s)", type(getattr(error, "original", error)).__name__)
        send = interaction.followup.send if interaction.response.is_done() else interaction.response.send_message
        await send("Couldn’t complete this request. Try again or ask staff to check the bot configuration.", ephemeral=True)

    async def verify(self, interaction: discord.Interaction):
        if interaction.guild_id != self.server.id or not self.user_role:
            return await interaction.response.send_message("Verification is unavailable here.", ephemeral=True)
        question = Question(interaction.user.id)
        prompt = question.prompt
        joined = interaction.user.joined_at if self.enforce_from else None
        if self.enforce_from and joined and joined.timestamp() >= self.enforce_from:
            prompt += f"\nServer verification deadline: <t:{int(joined.timestamp()) + 1800}:R>."
        await interaction.response.send_message(prompt, view=question, ephemeral=True)

    async def manage_tester(self, interaction: discord.Interaction, member: discord.Member, grant: bool):
        if not interaction.user.get_role(self.staff):
            return await interaction.response.send_message("Staff only.", ephemeral=True)
        if grant and (member.bot or member.pending or not member.get_role(self.user_role)):
            return await interaction.response.send_message("Choose a verified member.", ephemeral=True)
        await interaction.response.defer(ephemeral=True)
        edit = member.add_roles if grant else member.remove_roles
        await edit(self.role(interaction.guild, self.tester), reason=f"Tester change by {interaction.user.id}")
        await interaction.followup.send("Tester access updated.", ephemeral=True)

    async def ticket(self, interaction: discord.Interaction, description: app_commands.Range[str, 5, 1200]):
        await interaction.response.defer(ephemeral=True)
        guild, user = interaction.guild, interaction.user
        category = guild.get_channel(self.category)
        staff = guild.get_role(self.staff)
        if not isinstance(category, discord.CategoryChannel) or not staff or user.pending:
            raise RuntimeError("Check ticket configuration")
        name = f"{interaction.command.name}-{user.id}"
        async with self.lock:
            # Discord server hubs break fetch_channels in discord.py 2.7. Use the category cache.
            channel = discord.utils.get(category.text_channels, name=name, topic=f"ryven:{user.id}")
            if channel and (channel.permissions_for(guild.default_role).view_channel or any(
                target.id not in {guild.id, staff.id, user.id, guild.me.id}
                and perms.view_channel for target, perms in channel.overwrites.items()
            )):
                raise RuntimeError("Ticket privacy settings changed")
            if channel is None:
                access = discord.PermissionOverwrite(view_channel=True, send_messages=True, read_message_history=True)
                channel = await guild.create_text_channel(name, category=category, topic=f"ryven:{user.id}",
                    overwrites={guild.default_role: discord.PermissionOverwrite(view_channel=False),
                                staff: access, user: access, guild.me: access})
            await channel.send(f"**{interaction.command.name.title()}** from {user.mention}\n{description}",
                               suppress_embeds=True)
        await interaction.followup.send(f"Your private channel is {channel.mention}.", ephemeral=True)

    async def close_ticket(self, interaction: discord.Interaction):
        channel = interaction.channel
        if not interaction.user.get_role(self.staff) or not isinstance(channel, discord.TextChannel) or channel.category_id != self.category:
            return await interaction.response.send_message("Staff only, inside an open Ryven ticket.", ephemeral=True)
        uid = (channel.topic or "").removeprefix("ryven:")
        if not (channel.topic or "").startswith("ryven:") or not uid.isdigit() or channel.name not in (f"support-{uid}", f"bug-{uid}"):
            return await interaction.response.send_message("This isn’t an open ticket.", ephemeral=True)
        await interaction.response.defer(ephemeral=True)
        async with self.lock:
            overwrites = {k: v for k, v in channel.overwrites.items() if k.id != int(uid)}
            await channel.edit(name="closed-" + channel.name, overwrites=overwrites, topic="Archived by Ryven")
        await interaction.followup.send("Archived. Staff can still read this channel.", ephemeral=True)

    async def releases(self):
        async with self.stats_lock:
            if time.monotonic() >= self.cache_until:
                async with self.session.get(RELEASES + "/latest") as r:
                    r.raise_for_status()
                    latest = await r.json()
                total = 0
                for number in range(1, 101):
                    async with self.session.get(RELEASES, params={"per_page": 100, "page": number}) as r:
                        r.raise_for_status()
                        batch = await r.json()
                    total += sum(a["download_count"] for release in batch for a in release["assets"]
                                 if a["name"].lower().endswith(".exe"))
                    if len(batch) < 100:
                        break
                self.cached = latest["tag_name"], total
                self.cache_until = time.monotonic() + 600
            return self.cached

    async def stats(self, interaction: discord.Interaction):
        await interaction.response.defer(ephemeral=True)
        guild = await self.fetch_guild(self.server.id, with_counts=True)
        _, count = await self.releases()
        await interaction.followup.send(f"About {guild.approximate_member_count:,} server members · {count:,} Windows .exe downloads across public GitHub releases. Repeat downloads count.", ephemeral=True)

    async def version(self, interaction: discord.Interaction):
        await interaction.response.defer(ephemeral=True)
        version, _ = await self.releases()
        await interaction.followup.send(f"Latest stable release **{version}** · <{REPO}/releases/latest>", ephemeral=True)

    async def help(self, interaction: discord.Interaction):
        commands = self.tree.get_commands(guild=self.server)
        lines = [f"**/{cmd.name}** · {cmd.description}" for cmd in commands
                 if cmd.name not in {"tester", "close"} or interaction.user.get_role(self.staff)]
        await interaction.response.send_message("**Ryven commands**\n" + "\n".join(lines), ephemeral=True)

    async def download(self, interaction: discord.Interaction):
        await interaction.response.send_message(f"Official Windows download · <{REPO}/releases/latest>", ephemeral=True)

    async def status(self, interaction: discord.Interaction):
        await interaction.response.defer(ephemeral=True)
        try:
            version, _ = await self.releases()
            github = f"latest known version {version} (cached up to 10 minutes)"
        except (aiohttp.ClientError, asyncio.TimeoutError):
            github = "release data unavailable"
        await interaction.followup.send(f"Bot online · Discord latency {self.latency * 1000:.0f} ms · GitHub {github}", ephemeral=True)


async def invite(request):
    return page('Discord account linking is not active yet. You can still '
                '<a style="color:#c9adff" href="https://discord.gg/raJBnFbeqf">join the Ryven server</a> '
                'with the standard invite and press Verify in #verify.')


def invite_only():
    async def health(request):
        return web.json_response({"ready": False, "mode": "invite-only"})

    app = web.Application()
    app.router.add_get("/", invite)
    app.router.add_get("/join", invite)
    app.router.add_get("/health", health)
    return app


if __name__ == "__main__":
    required = ("PUBLIC_URL", "DISCORD_TOKEN", "GUILD_ID")
    if all(os.getenv(key) for key in required):
        client = Connected(os.environ)
        try:
            client.run(client.token)
        except discord.LoginFailure:
            log.error("Discord rejected the configured bot identity. Check Fly secrets.")
        else:
            raise SystemExit(0)
    web.run_app(invite_only(), port=int(os.getenv("PORT", "8080")), access_log=None)
