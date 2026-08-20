using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var webApp = builder.Build();

List<User> users = new List<User>
{
    new User { Id = 1, Name = "Bill", Age = 21 },
    new User { Id = 2, Name = "Bob", Age = 23 },
    new User { Id = 3, Name = "Tom", Age = 22 }
};

webApp.Run(async (ctx) =>
{
var route = ctx.Request.Path;
var reply = ctx.Response;
var req = ctx.Request;

reply.ContentType = "text/html; charset=utf-8";

string bootstrapLink = """
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css" rel="stylesheet">
    """;

if (route == "/")
{
await reply.WriteAsync($$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8">
            <title>Weather & Users Portal</title>
            {{bootstrapLink}}
        </head>
        <body class="container py-4">
            <h3 class="mb-3">Weather API Demo</h3>
            <form class="mb-4" method="get" action="/lookup">
                <div class="input-group">
                    <input type="text" class="form-control" name="place" placeholder="Enter city name..." required>
                    <button type="submit" class="btn btn-primary">Search</button>
                </div>
            </form>
            <h5>Quick links:</h5>
            <ul class="list-group">
                <li class="list-group-item"><a href="/london">London</a></li>
                <li class="list-group-item"><a href="/paris">Paris</a></li>
                <li class="list-group-item"><a href="/dnepr">Dnepr</a></li>
                <li class="list-group-item"><a href="/tokyo">Tokyo</a></li>
                <li class="list-group-item"><a href="/sydney">Sydney</a></li>
                <li class="list-group-item"><a href="/berlin">Berlin</a></li>
            </ul>

            <hr>
            <h3>User Management</h3>
            <form method="post" action="/add">
                <input type="text" name="name" placeholder="Name" required>
                <input type="number" name="age" placeholder="Age" required>
                <button type="submit" class="btn btn-success">Add User</button>
            </form>
            <form method="get" action="/searchuser">
                <input type="text" name="name" placeholder="Search by name">
                <button type="submit" class="btn btn-info">Search</button>
            </form>
            <a href="/users" class="btn btn-primary">Show Users</a>
            <a href="/sortbyname" class="btn btn-secondary">Sort by Name</a>
            <a href="/sortbyage" class="btn btn-secondary">Sort by Age</a>
        </body>
        </html>
        """);
}
else if (route == "/lookup" && req.Query.ContainsKey("place"))
{
string city = req.Query["place"];
await RenderWeather(city, reply, bootstrapLink);
}
else if (route == "/users")
{
int page = int.TryParse(req.Query["page"], out var p) ? p : 1;
int pageSize = 10;
var paged = users.Skip((page - 1) * pageSize).Take(pageSize).ToList();
await ShowUsers(paged, reply);

int totalPages = (int)Math.Ceiling(users.Count / (double)pageSize);
for (int i = 1; i <= totalPages; i++)
{
await reply.WriteAsync($"<a href='/users?page={i}' class='btn btn-sm btn-outline-primary'>{i}</a> ");
}
}
else if (route == "/add" && req.Method == "POST")
{
var form = await req.ReadFormAsync();
string name = form["name"];
int age = int.Parse(form["age"]);
int newId = users.Any() ? users.Max(u => u.Id) + 1 : 1;
users.Add(new User { Id = newId, Name = name, Age = age });
await reply.WriteAsync("<p>User added!</p><a href='/users'>Back</a>");
}
else if (route.StartsWithSegments("/delete"))
{
int id = int.Parse(route.Value!.Replace("/delete/", ""));
users.RemoveAll(u => u.Id == id);
await reply.WriteAsync("<p>User deleted!</p><a href='/users'>Back</a>");
}
else if (route == "/edit" && req.Method == "POST")
{
var form = await req.ReadFormAsync();
int id = int.Parse(form["id"]);
var user = users.FirstOrDefault(u => u.Id == id);
if (user != null)
{
user.Name = form["name"];
user.Age = int.Parse(form["age"]);
await reply.WriteAsync("<p>User updated!</p><a href='/users'>Back</a>");
}
}
else if (route == "/searchuser" && req.Query.ContainsKey("name"))
{
string searchName = req.Query["name"];
var found = users.Where(u => u.Name.Contains(searchName, StringComparison.OrdinalIgnoreCase)).ToList();
await ShowUsers(found, reply);
}
else if (route == "/sortbyname")
{
var sorted = users.OrderBy(u => u.Name).ToList();
await ShowUsers(sorted, reply);
}
else if (route == "/sortbyage")
{
var sorted = users.OrderBy(u => u.Age).ToList();
await ShowUsers(sorted, reply);
}
else
{
string city = route.Value!.Trim('/');
await RenderWeather(city, reply, bootstrapLink);
}
});

async Task RenderWeather(string city, HttpResponse reply, string bootstrapLink)
{
HttpClient http = new HttpClient();
HttpResponseMessage apiResponse = await http.GetAsync($"http://api.weatherapi.com/v1/current.json?key=YOUR_API_KEY&q={city}&aqi=no");

await reply.WriteAsync($"""
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset="utf-8">
        <title>Weather in {city}</title>
        {bootstrapLink}
    </head>
    <body class="container py-4">
    """);

if (apiResponse.IsSuccessStatusCode)
{
var data = await apiResponse.Content.ReadFromJsonAsync<MeteoData>();
if (data is not null)
{
await reply.WriteAsync($"""
            <h3>Weather in {data.location.name}, {data.location.country}</h3>
            <ul class="list-group mb-3">
                <li class="list-group-item">Celsius: {data.current.temp_c}°C</li>
                <li class="list-group-item">Fahrenheit: {data.current.temp_f}°F</li>
                <li class="list-group-item">Last Update: {data.current.last_updated}</li>
            </ul>
            <a href="/" class="btn btn-secondary">Back</a>
            """);
}
else
{
await reply.WriteAsync("<p class='text-danger'>Weather data parsing error!</p>");
}
}
else
{
await reply.WriteAsync("<p class='text-danger'>City not found or API error.</p>");
}

await reply.WriteAsync("</body></html>");
}

static async Task ShowUsers(List<User> list, HttpResponse reply)
{
await reply.WriteAsync("<h3>User List</h3><ul class='list-group'>");
foreach (var u in list)
{
await reply.WriteAsync($"""
        <li class="list-group-item">
            {u.Id}. {u.Name}, {u.Age} years
            <a href="/delete/{u.Id}" class="btn btn-sm btn-danger">Delete</a>
        </li>
        """);
}
await reply.WriteAsync("</ul><a href='/' class='btn btn-secondary'>Back</a>");
}

webApp.Run();


public class PlaceInfo
{
    public string name { get; set; } = string.Empty;
    public string region { get; set; } = string.Empty;
    public string country { get; set; } = string.Empty;
    public double lat { get; set; }
    public double lon { get; set; }
    public string tz_id { get; set; } = string.Empty;
    public long localtime_epoch { get; set; }
    public string localtime { get; set; } = string.Empty;
}

public class WeatherCondition
{
    public string text { get; set; } = string.Empty;
    public string icon { get; set; } = string.Empty;
    public int code { get; set; }
}

public class CurrentWeather
{
    public long last_updated_epoch { get; set; }
    public string last_updated { get; set; } = string.Empty;
    public double temp_c { get; set; }
    public double temp_f { get; set; }
    public int is_day { get; set; }
    public WeatherCondition condition { get; set; } = new WeatherCondition();
}

public class MeteoData
{
    public PlaceInfo location { get; set; } = new PlaceInfo();
    public CurrentWeather current { get; set; } = new CurrentWeather();
}



public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
}
