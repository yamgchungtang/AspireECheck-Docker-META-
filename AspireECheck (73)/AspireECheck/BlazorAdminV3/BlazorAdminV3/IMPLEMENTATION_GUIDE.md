# Security Implementation Guide

## Step-by-Step Implementation

### Step 1: Add NuGet Package (if needed)
```bash
dotnet add package Microsoft.AspNetCore.Identity
dotnet add package Microsoft.EntityFrameworkCore
dotnet add package System.IdentityModel.Tokens.Jwt
```

### Step 2: Register Services in Program.cs
```csharp
// Add before app.Build()
builder.Services.AddScoped<ILoginSecurityService, LoginSecurityService>();
builder.Services.AddScoped<IInputValidationService, InputValidationService>();

// After app = builder.Build()
app.UseHsts();
app.UseHttpsRedirection();
```

### Step 3: Update DbContext
```csharp
public class BlazorAppContextDb : DbContext
{
    // ... existing DbSets ...
    
    public DbSet<LoginAttempt> LoginAttempts { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<LoginAttempt>()
            .HasIndex(la => new { la.Username, la.IpAddress, la.AttemptTime });
    }
}
```

### Step 4: Create and Run Migration
```bash
cd BlazorAdminV3
dotnet ef migrations add AddLoginAttemptTracking
dotnet ef database update
```

### Step 5: Update Login.razor
- Replace error messages to use generic text
- Add input validation method `ValidateLoginInput()`
- Test client-side validation

### Step 6: Deploy New Controller
- Replace old LoginController with new one
- Ensure `[IgnoreAntiforgeryToken]` is on Login action
- Test rate limiting

### Step 7: Test Security Fixes

#### Test Rate Limiting:
1. Attempt login 6 times with wrong password
2. 6th attempt should return HTTP 429
3. Wait 15 minutes for lockout to expire

#### Test Input Validation:
1. Try username with special characters
2. Try password < 6 characters
3. Both should fail client-side + server-side

#### Test Error Messages:
1. Wrong username: "REDACTED_CONFIGURE_LOCALLY"
2. Wrong password: "REDACTED_CONFIGURE_LOCALLY" (same)
3. Check server logs for actual error

#### Test HTTPS:
1. Access login over HTTP
2. Should be rejected or redirected to HTTPS

### Step 8: Monitor and Maintain

#### Daily:
- Check audit logs for brute-force patterns
- Review failed login attempts

#### Weekly:
- Clean up old LoginAttempt records (>30 days)
- Review security headers with browser DevTools

#### Monthly:
- Update dependencies
- Review Azure Security Center recommendations
- Consider increasing security policies

---

## Code Integration Example

### appsettings.json additions:
```json
{
  "Tokens": {
    "Key": "your-256-bit-secret-key-here-min-32-chars",
    "Issuer": "yourapp",
    "Audience": "yourapp-users"
  },
  "Security": {
    "MaxFailedAttempts": 5,
    "LockoutDurationSeconds": 900,
    "FailedAttemptResetHours": 1
  }
}
```

### Startup Configuration Example:
```csharp
var builder = WebApplicationBuilder.CreateBuilder(args);

// Security services
builder.Services.AddScoped<ILoginSecurityService, LoginSecurityService>();
builder.Services.AddScoped<IInputValidationService, InputValidationService>();

// Add Antiforgery with secure defaults
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// Add session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// Add HSTS
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
    options.Preload = true;
});

var app = builder.Build();

// Security middleware
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// Custom security header middleware
app.Use(async (context, next) =>
{
    context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Add("X-Frame-Options", "DENY");
    context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
    
    await next();
});

app.UseRouting();
app.MapControllers();
app.Run();
```

---

## Common Issues & Solutions

### Issue: "Too many requests" on every login
**Solution:** Wait 15 minutes or clear LoginAttempts table manually

### Issue: 401 Unauthorized after successful login
**Solution:** Check JWT key in appsettings.json is 32+ characters

### Issue: HTTPS redirect loop
**Solution:** Check proxy headers in `GetClientIpAddress()`

### Issue: Rate limiting not working
**Solution:** Ensure LoginSecurityService is registered in DI container

---

## Security Verification Checklist

- [ ] HTTPS enforced (HSTS header present)
- [ ] Generic error messages displayed
- [ ] Rate limiting working (lockout after 5 attempts)
- [ ] Input validation rejecting invalid input
- [ ] Login attempts logged to database
- [ ] No hardcoded backdoor users
- [ ] JWT tokens not exposing sensitive claims
- [ ] HttpOnly cookies used for session
- [ ] X-CSRF token validation working
- [ ] Server logs don't expose user credentials

---

## Production Checklist

Before deploying to production:

- [ ] Database migrations applied
- [ ] appsettings.json configured correctly
- [ ] SSL certificate valid and non-expired
- [ ] HSTS preload list submission (optional)
- [ ] Logging/monitoring configured
- [ ] Backup strategy in place
- [ ] Incident response plan ready
- [ ] Security audit completed
- [ ] Penetration test performed
- [ ] OWASP Top 10 review completed

