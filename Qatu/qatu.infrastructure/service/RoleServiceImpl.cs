using System.Collections;
using System.Text.Json;
using FirebaseAdmin.Auth;
using qatu.application.service;
using Qatu.Domain.Enums;

namespace qatu.infrastructure.service;

public class RoleServiceImpl : IRoleService
{
    /**
     * Assign new roles to a specific user registered in firebase
     * This method can replace all the roles that were assign to the user before
     * 
     */
    public async Task AssignNewRolesAsync(string id, UserRole[] roles, CancellationToken cancellationToken = default)
    {
        var user = await FirebaseAuth.DefaultInstance.GetUserAsync(id, cancellationToken);

        var claims = user.CustomClaims != null
            ? new Dictionary<string, object>(user.CustomClaims)
            : new Dictionary<string, object>();

        claims["role"] = roles
            .Distinct()
            .Select(r => r.ToString())
            .ToArray();

        await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(id, claims, cancellationToken);
    }

    public async Task AddNewRoleAsync(string id, UserRole role, CancellationToken cancellationToken = default)
    {
        var user = await FirebaseAuth.DefaultInstance.GetUserAsync(id, cancellationToken);
        HashSet<string> roles = new HashSet<string>();
        if (user.CustomClaims != null &&
            user.CustomClaims.TryGetValue("role", out var value))
        {
            roles.UnionWith(ParseRoles(value));
        }
        roles.Add(role.ToString());

        var claims = user.CustomClaims != null
            ? new Dictionary<string, object>(user.CustomClaims)
            : new Dictionary<string, object>();

        claims["role"] = roles.ToArray();

        await FirebaseAuth.DefaultInstance.SetCustomUserClaimsAsync(id, claims, cancellationToken);
    }

    private IEnumerable<string> ParseRoles(object? value)
    {
        switch (value)
        {
            case null:
                return Enumerable.Empty<string>();
            case string single:
                return [single];
            case JsonElement { ValueKind: JsonValueKind.Array } element:
                return element.EnumerateArray()
                    .Where(e => e.ValueKind == JsonValueKind.String)
                    .Select(e => e.GetString()!);
            case JsonElement { ValueKind: JsonValueKind.String } element:
                return [element.GetString()!];
            case IEnumerable enumerable:
                return enumerable.Cast<object>()
                    .Select(x => x?.ToString())
                    .Where(s => !string.IsNullOrWhiteSpace(s))!;
            default:
                return Enumerable.Empty<string>();
        }
    }
}