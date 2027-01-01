# Ryven 2.1.0 · Connected

This is a separate, always-on Discord service. It runs one Discord Gateway connection and a small web server on port 8080. The launcher opens a browser and never receives Discord tokens. The existing GitHub release workflow continues to post announcements using the separate DISCORD_WEBHOOK repository secret.

## 1. Prepare your Discord server

Create a dedicated application at [Discord Developer Portal](https://discord.com/developers/applications). Use the Bot page for the bot token and OAuth2 for the client secret. Keep both private. Do not send them to anyone, paste them into chat, put them in GitHub variables or ship them in the launcher.

1. Install the bot into your Ryven server with Guild Install and the bot and applications.commands scopes. Leave the Interactions Endpoint URL empty. Enable Server Members Intent for automatic quarantine. Message Content and Presence are unnecessary. The bot syncs its configured guild commands at startup, so use a dedicated application.
2. Grant Create Instant Invite, Manage Roles, Manage Channels, View Channels, Send Messages and Read Message History. The bot needs these permissions in the tickets category and permission to post in the welcome channel. Leave Administrator off.
3. Create regular **Ryven User** and **Tester** roles. Put both below the bot role. Give them only the member or early-access permissions you want. Use a separate trusted **Staff** role above the bot. Never make a self-assignable role a staff role.
4. Create a welcome text channel and an open-tickets category. Hide the category from @everyone and grant staff and the bot access. Allow ordinary users to run slash commands in an accessible channel.
5. Enable Developer Mode under Discord user settings → Advanced. Right-click the server, each configured role, the welcome channel and the ticket category to copy their IDs. Use IDs, not names.
6. Set a privacy policy and terms for your app, explain the public welcome and ticket visibility, and decide how long to retain closed channels. Tell members to keep passwords, cookies and tokens out of tickets.

## 2. Activate the deployed app

Use the Dockerfile in this directory and configure the environment variables in .env.example through the hosting provider. For Fly, choose your own app name in fly.toml. Set PUBLIC_URL to the public HTTPS origin, GUILD_ID to the server ID and DISCORD_TOKEN to the bot token. Use numeric IDs for roles and channels.

Register PUBLIC_URL followed by /callback as a Discord OAuth2 redirect before configuring DISCORD_CLIENT_SECRET. Without the client secret, the join page offers the standard Ryven invite. Check /health for ready, quarantine_monitor and linking separately.
Keep one instance running. Authorization states expire after five minutes and are held in memory. A restart cancels pending joins. Avoid logging callback query strings. Fly usage may incur charges. Check organization billing for trial limits before relying on continuous Discord availability.

## Verification deadlines

Keep the Member, Verified, Unverified, Quarantined and Ryven User roles below the bot. QUARANTINE_FROM is a fixed Unix timestamp in seconds. Keep it unchanged across deployments. Unset it to disable automatic enforcement.

Every 30 seconds, Ryven checks join times. Only arrivals from the activation timestamp are eligible. Bots, members with Member or Verified, staff, administrators and the owner are exempt. Verification grants Member, Verified and Ryven User. Expiration grants Quarantined and removes Unverified. After manual review, grant Verified and Member before removing Quarantined to prevent re-quarantine.

Check /health for quarantine_monitor = true. The bot checks for Server Members Intent automatically and catches up on missed deadlines when access returns.

## 3. Check the service before release

- Visit /join in your browser. Cancel first. No account should be added. Then authorize a consenting test account. The bot uses identify and guilds.join, checks a one-time browser state, adds the account to your one configured server, then requests token revocation. It never persists access or refresh tokens.
- If Discord requires screening, accept the rules first and run /verify. Existing members can also use /verify. The role confirms Discord membership only. It does not prove installation, identity outside Discord or ownership of a Roblox account.
- Verify a welcome posts once when the User role is granted. The bot has no general member-join listener. Direct invite users run /verify.
- Try /tester with a normal account and with staff. Check grant and revoke, plus access to any tester-only channels you configure.
- Open /bug and /support with a description. Each creates or reuses a separate channel for that user and ticket type. Confirm a second ordinary member cannot view it. Staff and Discord administrators can see the content. Staff use /close to remove requester access and mark it closed. Closed tickets stay in the same category. Move or delete them per your retention policy before the category fills.
- Try /version, /download, /stats and /status. Counts are approximate server members and total public GitHub .exe downloads including repeat downloads. Release data is cached for ten minutes. These commands do not collect launcher telemetry.
- For automatic release announcements, keep the existing DISCORD_WEBHOOK GitHub Actions secret and the discord-release workflow enabled. No duplicate bot announcement is sent.

## 4. Connect the launcher

In soax-labs/Ryven → Settings → Secrets and variables → Actions → Variables, set **RYVEN_DISCORD_ORIGIN** to your public HTTPS origin only. It must match PUBLIC_URL. No client secret or bot token belongs in the Ryven repository.

Build the 2.1.0 source again after setting the variable. For a local build set the PowerShell environment variable $env:RyvenDiscordOrigin to the same origin before dotnet build. Check that the Join button opens /join and Skip opens no browser. Previously prompted users can use About → Discord. A build made without a valid origin keeps the standard Ryven Discord invite. Updating the variable does not change existing executables.

## Local tests

Python 3.12 is the Docker target. Install requirements.txt in a virtual environment, then run python -m unittest -v here. The test suite uses fake credentials and mocked service responses. For live startup set the required environment variables and run python bot.py.

[Discord OAuth2](https://docs.discord.com/developers/topics/oauth2) · [Add Guild Member](https://docs.discord.com/developers/resources/guild#add-guild-member) · [Discord developer policy](https://support-dev.discord.com/hc/en-us/articles/8563934450327-Discord-Developer-Policy)
