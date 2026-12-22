# The same, with every HTTP/2 frame and every read of a body in the log of the program that saw it.
. "$GITHUB_WORKSPACE/proof/publish.sh"
timeout 2700 env 'Logging__LogLevel__Microsoft.AspNetCore.Server.Kestrel=Trace' dotnet "$A/stall/Stall.dll" gesture "$A" "$O/gesture" 25
