# leaves a gap so another session's test game gets a turn, then waits until the user's game and my own test games are closed and 8 GB are free (at most 40 minutes)
sleep 35
for i in $(seq 1 240); do
  r=$(powershell -NoProfile -ExecutionPolicy Bypass -File D:/KSP_Dev/carriertest/safe.ps1 | tr -d '\r'); [ "$r" = go ] && exit 0; sleep 10
done; echo "NOT STARTED: $r"; exit 5
