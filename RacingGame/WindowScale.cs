using Silk.NET.GLFW;
using Silk.NET.Windowing;

namespace RacingGame;

internal static class WindowScale
{
    /// <summary>
    /// Gets the display scale chosen in the system settings, for example 1.5 for 150 %. Silk.NET does not wrap this
    /// function of GLFW, so it is called through its address.
    /// </summary>
    public static unsafe float Get(IWindow window)
    {
        var getContentScale = (delegate* unmanaged[Cdecl]<nint, float*, float*, void>)
            GlfwProvider.GLFW.Value.Context.GetProcAddress("glfwGetWindowContentScale");

        float horizontal, vertical;
        getContentScale(window.Handle, &horizontal, &vertical);

        return vertical;
    }
}
