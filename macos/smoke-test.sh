#!/bin/bash
# CI only: runs the packed program against a stand-in `claude` and photographs the screen.
set -euo pipefail
out="$1"
root="$(cd "$(dirname "$0")/.." && pwd)"

[ ! -e "$HOME/.local/bin/claude" ] || { echo "a real claude is installed, refusing to replace it" >&2; exit 1; }
mkdir -p "$HOME/.local/bin" "$out"
cat > "$HOME/.local/bin/claude" <<'EOF'
#!/bin/bash
echo "$*" >> /tmp/claude-calls.txt
if [ "$1" = auth ]; then
  echo '{"loggedIn": true, "email": "someone@example.com", "subscriptionType": "max"}'
else
  reset=$(date -u -v+2H +%Y-%m-%dT%H:00:00+00:00); week=$(date -u -v+3d +%Y-%m-%dT16:00:00+00:00)
  echo '{"type":"system"}'
  echo '{"type":"assistant","usage_report":{"rate_limits":{"limits":[{"kind":"session","percent":42,"resets_at":"'$reset'"},{"kind":"weekly_all","percent":73,"resets_at":"'$week'"}],"extra_usage":{"is_enabled":true,"monthly_limit":5000,"used_credits":1250,"currency":"USD"}}}}'
fi
EOF
chmod +x "$HOME/.local/bin/claude"

mount="$(mktemp -d)"
hdiutil attach -quiet -nobrowse -mountpoint "$mount" "$root/dist/AIStatus.dmg"
cp -R "$mount/AI Status.app" /Applications/
hdiutil detach -quiet "$mount"
lipo -archs "/Applications/AI Status.app/Contents/MacOS/AIStatus"

defaults write com.avaryclan.aistatus detailed -bool true
open "/Applications/AI Status.app"
sleep 10
pgrep -x AIStatus || { echo "the program is not running" >&2; exit 1; }
cat /tmp/claude-calls.txt
grep -q '^-p /usage' /tmp/claude-calls.txt
grep -q '^auth status' /tmp/claude-calls.txt
screencapture -x "$out/screen.png" || echo "screen capture is not available here"
ps -o rss=,%cpu= -p "$(pgrep -x AIStatus)"
pkill -x AIStatus
