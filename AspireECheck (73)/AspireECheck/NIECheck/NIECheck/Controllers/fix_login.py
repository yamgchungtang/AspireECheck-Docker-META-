import io

path = "LoginController.cs"
with io.open(path, "r", encoding="utf-8", newline="") as f:
    text = f.read()

edits = [
    ("        public async Task<LoginResult_Model> SpecialLogin([FromBody] UserConfirmData userData)\n",
     "        public async Task<LoginResult_Model> SpecialLogin([FromBody] UserConfirmData userData, CancellationToken ct = default)\n", 1),
    ("            result = await Login(login);\n",
     "            result = await Login(login, ct);\n", 1),

    ("        public async Task<Result_Model> SpecialLogout()\n",
     "        public async Task<Result_Model> SpecialLogout(CancellationToken ct = default)\n", 1),

    ("        public async Task<LoginResult_Model> Login(InputLoginDt login)\n",
     "        public async Task<LoginResult_Model> Login(InputLoginDt login, CancellationToken ct = default)\n", 1),
    ("                                DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName);\n",
     "                                DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), login.UserName, ct);\n", 1),

    ("        public async Task<Result_Model> Logout()\n",
     "        public async Task<Result_Model> Logout(CancellationToken ct = default)\n", 1),

    ("        public LoginResult_Model LoginCheck()\n",
     "        public LoginResult_Model LoginCheck(CancellationToken ct = default)\n", 1),

    ("        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDt model)\n",
     "        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDt model, CancellationToken ct = default)\n", 1),
    ("                        DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), model.UserName);\n",
     "                        DateTimeOffset? dt = await LastOKActionInDays(int.Parse(v), model.UserName, ct);\n", 1),

    ("        public async Task<RefreshResult_Model> RefreshToken(TokenModel? tokenModel)\n",
     "        public async Task<RefreshResult_Model> RefreshToken(TokenModel? tokenModel, CancellationToken ct = default)\n", 1),

    ("        public async Task<Result_Model> Revoke(string username)\n",
     "        public async Task<Result_Model> Revoke(string username, CancellationToken ct = default)\n", 1),

    ("        public async Task<Result_Model> RevokeAll()\n",
     "        public async Task<Result_Model> RevokeAll(CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastOKLogin(string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastOKLogin(string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastLogin(string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastLogin(string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastLoginSameIP(string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastLoginSameIP(string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastLogout(string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastLogout(string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastOKAction(string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastOKAction(string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastOKActionInDays(int nDays = 30, string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastOKActionSameIPInDays(int nDays = 30, string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastOKActionSameIPInDays(int nDays = 30, string? username = \"\", CancellationToken ct = default)\n", 1),

    ("        public async Task<DateTimeOffset?> LastOKActionSameIPandPortInDays(int nDays = 30, string? username = \"\")\n",
     "        public async Task<DateTimeOffset?> LastOKActionSameIPandPortInDays(int nDays = 30, string? username = \"\", CancellationToken ct = default)\n", 1),

    ("            \"\")\n",
     "            \"\", CancellationToken ct = default)\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in edits:
    actual = text.count(old)
    assert actual == expect, f"expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

if "using System.Threading;" not in text:
    text = text.replace("using System.Security.Cryptography.Xml;\n", "using System.Security.Cryptography.Xml;\nusing System.Threading;\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8", newline="") as f:
    f.write(text)

print(f"OK LoginController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
