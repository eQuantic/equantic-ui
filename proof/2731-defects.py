# The wrong versions of #2731, each behind EQ_DEFECT, written into the tree it is given.
import sys
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
def edit(path,pairs):
    p=sys.argv[1]+'/src/eQuantic.UI.Server/'+path; s=open(p,encoding='utf-8').read()
    for a,b in pairs:
        assert s.count(a)==1,(path,s.count(a),a[:80]); s=s.replace(a,b)
    open(p,'w',encoding='utf-8').write(s)
edit('ServerActionsEndpoint.cs',[
 ('when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)',f'when ({D} is "main" || ex.StatusCode == StatusCodes.Status413PayloadTooLarge)'),
 ('''the {MaxSize}-byte limit", maxRequestBodySize);
            context.Response.StatusCode = ex.StatusCode;''','''the {MaxSize}-byte limit", maxRequestBodySize);
            context.Response.StatusCode = 413;'''),
 ('if (ex.StatusCode == StatusCodes.Status400BadRequest && context.Request.ContentLength is { } length)',
  f'''if ({D} is "status-alone") _logger.LogWarning(ex, "Server Action request body exceeded the {{MaxSize}}-byte limit", maxRequestBodySize);
            else if (({D} is "always-ended" || ex.StatusCode == StatusCodes.Status400BadRequest) && context.Request.ContentLength is {{ }} length)'''),
 ('''            context.Response.StatusCode = ex.StatusCode;
            await WriteErrorResponse(context, "The request body did not''',f'''            context.Response.StatusCode = {D} is "always-400" ? 400 : ex.StatusCode;
            await WriteErrorResponse(context, "The request body did not'''),
])
edit('ServerEvents/ServerEventsEndpoints.cs',[
 ('JsonDocument.ParseAsync(new BoundedReadStream(http.Request.Body, MaxBodyBytes),',f'JsonDocument.ParseAsync({D} is "main" or "kestrel-alone" ? http.Request.Body : new BoundedReadStream(http.Request.Body, MaxBodyBytes),'),
 ('http.Response.StatusCode = refused.StatusCode;',f'http.Response.StatusCode = {D} is "main" ? 400 : {D} is "always-large" ? 413 : refused.StatusCode;'),
])
