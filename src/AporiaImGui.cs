using System;
using System.Collections.Generic;
using ImGuiNET;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;

namespace Aporia
{
    /// <summary>
    /// Dear ImGui inside Unity by re-emitting ImGui's vertex buffers through immediate-mode GL in OnGUI.
    /// Never hooks Present (detected, and invisible in a headset). Self-contained: no Infinium dependency.
    /// </summary>
    [MelonLoader.RegisterTypeInIl2Cpp]
    public unsafe class AporiaImGui : MonoBehaviour
    {
        public AporiaImGui(IntPtr ptr) : base(ptr) { }

        private const float FontSize = 18f;
        private const float Scale = 1.5f;
        private const string PreferredFont = @"C:\Windows\Fonts\segoeui.ttf";
        private const KeyCode ToggleKey = KeyCode.Insert;

        /// <summary>Drawn once a frame between NewFrame and Render.</summary>
        public static event Action OnLayout;

        public static bool Visible { get; private set; }
        public static bool Ready { get; private set; }

        private static IntPtr _context;
        private static AporiaImGui _instance;
        private Material _material;
        private Texture2D _fontAtlas;

        // Textures a draw command can name beyond the font atlas (ImGui texture ids are opaque). 1 is the atlas.
        private static readonly Dictionary<IntPtr, Texture> _textures = new Dictionary<IntPtr, Texture>();
        private static int _nextTextureId = 2;

        /// <summary>Claims an id for a texture so draw lists (ImGui.Image) can reference it.</summary>
        public static IntPtr Register(Texture texture)
        {
            if (texture == null) return IntPtr.Zero;
            var id = (IntPtr)_nextTextureId++;
            _textures[id] = texture;
            return id;
        }
        private bool _started;
        private bool _drawReported;

        private CursorLockMode _lockWas;
        private bool _cursorWas, _grabbed;

        public static void Install()
        {
            try
            {
                if (_instance != null) return;

                // Disk-mod load gets MelonLoader's attribute sweep; register anyway so a memory-load path is also safe. No-op if already done.
                Inject<AporiaImGui>();

                var host = new GameObject("Aporia_ImGui");
                UnityEngine.Object.DontDestroyOnLoad(host);
                _instance = host.AddComponent<AporiaImGui>();
                Log.Msg("Aporia overlay host created.");
            }
            catch (Exception ex) { Log.Error("Aporia overlay host could not be created", ex); }
        }

        private static void Inject<T>()
        {
            try
            {
                Type t = typeof(T);
                if (!ClassInjector.IsTypeRegisteredInIl2Cpp(t)) ClassInjector.RegisterTypeInIl2Cpp(t);
            }
            catch (Exception ex) { Log.Warn("Aporia: " + typeof(T).Name + " Il2Cpp register failed: " + ex.Message); }
        }

        void Awake()
        {
            try { useGUILayout = false; } catch { }
            Setup();
        }

        private void Setup()
        {
            try
            {
                if (_context == IntPtr.Zero) _context = ImGui.CreateContext();
                ImGui.SetCurrentContext(_context);

                ImGuiIOPtr io = ImGui.GetIO();
                io.Fonts.Clear();
                if (System.IO.File.Exists(PreferredFont))
                    io.Fonts.AddFontFromFileTTF(PreferredFont, FontSize * Scale);
                else
                    io.Fonts.AddFontDefault();

                io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int w, out int h, out int bpp);
                _fontAtlas = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                };
                _fontAtlas.LoadRawTextureData(pixels, w * h * bpp);
                _fontAtlas.Apply();
                io.Fonts.SetTexID((IntPtr)1);

                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) { Log.Warn("Aporia: Sprites/Default missing; overlay disabled."); return; }
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = _fontAtlas };

                AporiaTheme.Apply();
                AporiaAssets.Load();
                AporiaMenu.Hook();

                _started = true;
                Ready = true;
                Log.Msg($"Aporia overlay ready: atlas {w}x{h}. Press {ToggleKey} to open.");
            }
            catch (Exception ex) { Log.Error("Aporia overlay setup failed", ex); }
        }

        void Update()
        {
            try { if (Input.GetKeyDown(ToggleKey)) SetVisible(!Visible); } catch { }
        }

        internal static void SetVisible(bool state)
        {
            Visible = state;
            if (_instance != null) _instance.ApplyCursor(state);
        }

        private void ApplyCursor(bool state)
        {
            try
            {
                if (state && !_grabbed)
                {
                    _lockWas = Cursor.lockState; _cursorWas = Cursor.visible; _grabbed = true;
                    Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
                }
                else if (!state && _grabbed)
                {
                    _grabbed = false; Cursor.lockState = _lockWas; Cursor.visible = _cursorWas;
                }
                if (_context != IntPtr.Zero)
                {
                    ImGui.SetCurrentContext(_context);
                    ImGui.GetIO().MouseDrawCursor = state;
                }
            }
            catch { }
        }

        void LateUpdate()
        {
            // Keep the pointer free while the menu is up, otherwise the camera turns with the mouse.
            try
            {
                if (Visible)
                {
                    if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                    if (Cursor.visible) Cursor.visible = false;
                }
            }
            catch { }
        }

        void OnGUI()
        {
            if (!_started || _material == null) return;
            try
            {
                ImGui.SetCurrentContext(_context);
                ImGuiIOPtr io = ImGui.GetIO();
                io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
                io.DisplaySize = new System.Numerics.Vector2(Screen.width, Screen.height);
                io.DisplayFramebufferScale = new System.Numerics.Vector2(1f, 1f);
                io.DeltaTime = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);

                io.MousePos = new System.Numerics.Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                io.MouseDown[0] = Input.GetMouseButton(0);
                io.MouseDown[1] = Input.GetMouseButton(1);
                io.MouseDown[2] = Input.GetMouseButton(2);
                io.MouseWheel = Input.mouseScrollDelta.y;
                io.MouseDrawCursor = Visible;

                ProcessKeyboard(io);

                if (Event.current == null || Event.current.type != EventType.Repaint) return;

                ImGui.NewFrame();
                try { OnLayout?.Invoke(); }
                catch (Exception ex) { Log.Error("Aporia layout threw", ex); }
                ImGui.Render();

                Draw(ImGui.GetDrawData());
            }
            catch (Exception ex) { Log.Error("Aporia frame failed", ex); }
        }

        private static void ProcessKeyboard(ImGuiIOPtr io)
        {
            Event e = Event.current;
            if (e == null) return;
            io.AddKeyEvent(ImGuiKey.ModCtrl, e.control);
            io.AddKeyEvent(ImGuiKey.ModShift, e.shift);
            io.AddKeyEvent(ImGuiKey.ModAlt, e.alt);
            if (e.type == EventType.KeyDown)
            {
                ImGuiKey k = MapKey(e.keyCode);
                if (k != ImGuiKey.None) io.AddKeyEvent(k, true);
                char c = e.character;
                if (c != 0 && c != '\n' && c != '\r' && c != '\t' && !char.IsControl(c)) io.AddInputCharacter(c);
            }
            else if (e.type == EventType.KeyUp)
            {
                ImGuiKey k = MapKey(e.keyCode);
                if (k != ImGuiKey.None) io.AddKeyEvent(k, false);
            }
        }

        private static ImGuiKey MapKey(KeyCode kc)
        {
            if (kc >= KeyCode.A && kc <= KeyCode.Z) return ImGuiKey.A + (int)(kc - KeyCode.A);
            if (kc >= KeyCode.Alpha0 && kc <= KeyCode.Alpha9) return ImGuiKey._0 + (int)(kc - KeyCode.Alpha0);
            if (kc >= KeyCode.F1 && kc <= KeyCode.F12) return ImGuiKey.F1 + (int)(kc - KeyCode.F1);
            switch (kc)
            {
                case KeyCode.Backspace: return ImGuiKey.Backspace;
                case KeyCode.Tab: return ImGuiKey.Tab;
                case KeyCode.Return: case KeyCode.KeypadEnter: return ImGuiKey.Enter;
                case KeyCode.Escape: return ImGuiKey.Escape;
                case KeyCode.Space: return ImGuiKey.Space;
                case KeyCode.Delete: return ImGuiKey.Delete;
                case KeyCode.LeftArrow: return ImGuiKey.LeftArrow;
                case KeyCode.RightArrow: return ImGuiKey.RightArrow;
                case KeyCode.UpArrow: return ImGuiKey.UpArrow;
                case KeyCode.DownArrow: return ImGuiKey.DownArrow;
                case KeyCode.LeftControl: case KeyCode.RightControl: return ImGuiKey.LeftCtrl;
                case KeyCode.LeftShift: case KeyCode.RightShift: return ImGuiKey.LeftShift;
                default: return ImGuiKey.None;
            }
        }

        private void Draw(ImDrawDataPtr data)
        {
            if (data.CmdListsCount == 0) return;
            int sh = Screen.height;
            GL.PushMatrix();
            try
            {
                for (int n = 0; n < data.CmdListsCount; n++)
                {
                    ImDrawListPtr list = data.CmdLists[n];
                    ImDrawVert* verts = (ImDrawVert*)list.VtxBuffer.Data;
                    ushort* idx = (ushort*)list.IdxBuffer.Data;

                    for (int c = 0; c < list.CmdBuffer.Size; c++)
                    {
                        ImDrawCmdPtr cmd = list.CmdBuffer[c];
                        if (cmd.ElemCount == 0) continue;
                        System.Numerics.Vector4 clip = cmd.ClipRect;
                        float left = Mathf.Max(clip.X, 0f), top = Mathf.Max(clip.Y, 0f);
                        float right = Mathf.Min(clip.Z, Screen.width), bottom = Mathf.Min(clip.W, sh);
                        if (right <= left || bottom <= top) continue;

                        GL.Viewport(new Rect(left, sh - bottom, right - left, bottom - top));
                        GL.LoadPixelMatrix(left, right, bottom, top);

                        ImDrawVert* baseV = verts + cmd.VtxOffset;
                        uint start = cmd.IdxOffset;
                        int count = (int)cmd.ElemCount;

                        Texture bound = _fontAtlas;
                        if (cmd.TextureId != (IntPtr)1 && _textures.TryGetValue(cmd.TextureId, out Texture custom) && custom != null)
                            bound = custom;
                        if (_material.mainTexture != bound) _material.mainTexture = bound;

                        _material.SetPass(0);
                        GL.Begin(GL.TRIANGLES);
                        for (int i = 0; i < count; i++)
                        {
                            ImDrawVert* v = baseV + idx[start + i];
                            uint p = v->col;
                            GL.Color(new Color((p & 0xFF) / 255f, ((p >> 8) & 0xFF) / 255f, ((p >> 16) & 0xFF) / 255f, ((p >> 24) & 0xFF) / 255f));
                            GL.TexCoord2(v->uv.X, v->uv.Y);
                            GL.Vertex3(v->pos.X, v->pos.Y, 0f);
                        }
                        GL.End();
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_drawReported) { _drawReported = true; Log.Error("Aporia draw failed; overlay not visible", ex); }
            }
            finally
            {
                GL.PopMatrix();
                GL.Viewport(new Rect(0f, 0f, Screen.width, sh));
            }
        }
    }
}
