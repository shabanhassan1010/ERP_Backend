namespace ErpSystem.API.Helper;

// Put it on an endpoint that a person may use while the first password is not changed yet. Every other endpoint refuses them.
[AttributeUsage(AttributeTargets.Method)]
public class AllowBeforePasswordChangeAttribute : Attribute
{
}
