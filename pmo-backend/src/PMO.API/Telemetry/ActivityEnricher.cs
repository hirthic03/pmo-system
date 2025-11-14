using System.Diagnostics;

namespace PMO.API.Telemetry;

public class ActivityEnricher : IDisposable
{
    private readonly IDisposable? listener;
    
    public ActivityEnricher()
    {
        listener = DiagnosticListener.AllListeners.Subscribe(new DiagnosticObserver());
    }
    
    public void Dispose()
    {
        listener?.Dispose();
    }
    
    private class DiagnosticObserver : IObserver<DiagnosticListener>
    {
        public void OnCompleted() { }
        public void OnError(Exception error) { }
        
        public void OnNext(DiagnosticListener value)
        {
            if (value.Name == "Microsoft.AspNetCore")
            {
                value.Subscribe(new KeyValueObserver());
            }
        }
    }
    
    private class KeyValueObserver : IObserver<KeyValuePair<string, object?>>
    {
        public void OnCompleted() { }
        public void OnError(Exception error) { }
        
        public void OnNext(KeyValuePair<string, object?> value)
        {
            var activity = Activity.Current;
            if (activity == null) return;
            
            // Add custom tags based on the event
            switch (value.Key)
            {
                case "Microsoft.AspNetCore.Hosting.HttpRequestIn.Start":
                    if (value.Value != null)
                    {
                        var httpContext = value.Value.GetType()
                            .GetProperty("HttpContext")?.GetValue(value.Value);
                        
                        if (httpContext != null)
                        {
                            var user = httpContext.GetType()
                                .GetProperty("User")?.GetValue(httpContext);
                            
                            if (user != null)
                            {
                                var identity = user.GetType()
                                    .GetProperty("Identity")?.GetValue(user);
                                
                                if (identity != null)
                                {
                                    var name = identity.GetType()
                                        .GetProperty("Name")?.GetValue(identity)?.ToString();
                                    
                                    if (!string.IsNullOrEmpty(name))
                                    {
                                        activity.SetTag("user.id", name);
                                    }
                                }
                            }
                        }
                    }
                    break;
            }
        }
    }
}