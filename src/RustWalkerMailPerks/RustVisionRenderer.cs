// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace RustWalkerMailPerks
{


    internal sealed class RustVisionRenderer : IRenderer
    {
        private readonly ICoreClientAPI capi;
        private readonly IShaderProgram prog;
        private readonly MeshRef quadMesh;

        private readonly Func<bool> getWanted;
        private readonly Func<bool> getGearOk;
        private readonly Action? onAutoDisable;

        private bool disposed;


        private float intensity;
        private float targetIntensity;


        public float CurrentIntensity01 => intensity;


        private double sampleAccum;
        private float lastLight01 = 1f;


        private double timeSec;


        private bool warmupPending = true;
        private int warmupAttempts;


        private bool loggedDepth;


        private bool loggedTransparent;


        private int cachedTransparentFbIdx = int.MinValue;


        private const double LightSampleHz = 12.0;
        private const float TauUpSeconds   = 0.35f;
        private const float TauDownSeconds = 4.50f;
        private const float MinDrawIntensity = 0.0025f;

        public double RenderOrder => 0.89;



        public int RenderRange => 9999;

        public RustVisionRenderer(
            ICoreClientAPI capi,
            IShaderProgram prog,
            MeshRef quadMesh,
            Func<bool> getWanted,
            Func<bool> getGearOk,
            Action? onAutoDisable = null)
        {
            this.capi = capi;
            this.prog = prog;
            this.quadMesh = quadMesh;
            this.getWanted = getWanted;
            this.getGearOk = getGearOk;
            this.onAutoDisable = onAutoDisable;
        }

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {

            if (stage != EnumRenderStage.AfterBlit) return;
            if (capi?.World == null || capi.World.Player == null || capi.World.Player.Entity == null) return;
            if (disposed) return;
            if (prog == null || quadMesh == null) return;

            timeSec += deltaTime;
            if (deltaTime < 0) deltaTime = 0;

            bool wanted = SafeBool(getWanted);
            bool gearOk = SafeBool(getGearOk);


            sampleAccum += deltaTime;
            if (sampleAccum >= (1.0 / LightSampleHz))
            {
                sampleAccum = 0;
                lastLight01 = SamplePlayerLight01();
                float darkIntensity = ComputeDarknessIntensity(lastLight01);

                targetIntensity = (wanted && gearOk) ? darkIntensity : 0f;


                if (wanted && !gearOk)
                {
                    onAutoDisable?.Invoke();
                }
            }


            float tau = (targetIntensity > intensity) ? TauUpSeconds : TauDownSeconds;
            float alpha = 1f - (float)Math.Exp(-deltaTime / Math.Max(0.0001f, tau));
            intensity = Lerp(intensity, targetIntensity, alpha);


            if (warmupPending)
            {
                try
                {
                    FrameBufferRef fbWarm = capi.Render.FrameBuffers[(int)EnumFrameBuffer.Primary];
                    int texIdWarm = 0;
                    try
                    {
                        var ids = fbWarm?.ColorTextureIds;
                        if (ids != null && ids.Length > 0) texIdWarm = ids[0];
                    }
                    catch {  }

                    if (texIdWarm != 0)
                    {
                        DrawFullscreen(texIdWarm, 0, 0, 0f);
                        warmupPending = false;
                    }
                }
                catch
                {
                    warmupAttempts++;

                    if (warmupAttempts >= 3) warmupPending = false;
                }
            }

            if (intensity <= MinDrawIntensity)
            {
                return;
            }

            FrameBufferRef fb = capi.Render.FrameBuffers[(int)EnumFrameBuffer.Primary];
            int sceneTexId = 0;
            try
            {
                var ids = fb?.ColorTextureIds;
                if (ids != null && ids.Length > 0) sceneTexId = ids[0];
            }
            catch {  }
            if (sceneTexId == 0) return;

            int depthTexId = 0;
            try { depthTexId = TryGetDepthTextureId(fb); } catch { }

            if (!loggedDepth && depthTexId != 0)
            {
                loggedDepth = true;
                try { capi.Logger.Notification("[RustVision] Depth-based sky mask active (depthTexId={0})", depthTexId); } catch { }
            }

            int transparentTexId = 0;
            try { transparentTexId = TryGetTransparentTextureId(); } catch { }

            if (!loggedTransparent && transparentTexId != 0)
            {
                loggedTransparent = true;
                try { capi.Logger.Notification("[RustVision] transparentTex active (texId={0})", transparentTexId); } catch { }
            }

            DrawFullscreen(sceneTexId, depthTexId, transparentTexId, intensity);
        }

        private void DrawFullscreen(int sceneTexId, int depthTexId, int transparentTexId, float t)
        {
            if (sceneTexId == 0) return;
            if (prog == null || prog.Disposed) return;

            bool used = false;

            try
            {
                capi.Render.GlDisableCullFace();

                capi.Render.GLDisableDepthTest();
                capi.Render.GlToggleBlend(false);

                prog.Use();
                used = true;



                prog.BindTexture2D("primaryScene", sceneTexId, 0);



int hasDepth = (depthTexId != 0) ? 1 : 0;
try { prog.Uniform("uHasDepth", hasDepth); } catch { }

if (hasDepth == 1)
{
    try { prog.BindTexture2D("depthTex", depthTexId, 1); } catch { }
}


int hasTransparent = (transparentTexId != 0) ? 1 : 0;
try { prog.Uniform("uHasTransparent", hasTransparent); } catch { }

if (hasTransparent == 1)
{
    try { prog.BindTexture2D("transparentTex", transparentTexId, 2); } catch { }
}
                prog.Uniform("uIntensity", t);
                prog.Uniform("uTime", (float)timeSec);

                capi.Render.RenderMesh(quadMesh);
            }
            catch (Exception e)
            {
                try { capi.Logger.Warning("[RustWalkerMailPerks] RustVision draw failed: {0}", e); } catch { }
            }
            finally
            {
                if (used)
                {
                    try { prog.Stop(); } catch { }
                }


                ForceNoShaderBound();




                try { capi.Render.GlToggleBlend(true); } catch { }
                try { capi.Render.GLDisableDepthTest(); } catch { }
                try { capi.Render.GlDisableCullFace(); } catch { }
            }
        }


        private void ForceNoShaderBound()
        {
            try
            {
                object rapi = capi.Render;
                var rt = rapi.GetType();

                foreach (string propName in new[] { "CurrentActiveShader", "CurrentShaderProgram", "CurrentShader" })
                {
                    var prop = rt.GetProperty(propName);
                    if (prop == null) continue;

                    var cur = prop.GetValue(rapi) as IShaderProgram;
                    if (cur != null && !cur.Disposed)
                    {
                        try { cur.Stop(); } catch { }
                    }

                    if (prop.CanWrite)
                    {
                        try { prop.SetValue(rapi, null); } catch { }
                    }
                }


                foreach (string mName in new[] { "GlUseProgram", "GLUseProgram", "UseProgram" })
                {
                    var mi = rt.GetMethod(mName, new[] { typeof(int) });
                    if (mi != null)
                    {
                        try { mi.Invoke(rapi, new object[] { 0 }); } catch { }
                    }
                }
            }
            catch { }
        }


        private static int TryGetDepthTextureId(FrameBufferRef fb)
        {
            if (fb == null) return 0;

            try
            {
                var t = fb.GetType();


                foreach (string name in new[] { "DepthTextureId", "DepthTexId" })
                {
                    var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (p != null)
                    {
                        object v = p.GetValue(fb);
                        if (v is int i && i != 0) return i;
                    }

                    var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f != null)
                    {
                        object v = f.GetValue(fb);
                        if (v is int i && i != 0) return i;
                    }
                }


                foreach (string name in new[] { "DepthTextureIds", "DepthTexIds" })
                {
                    var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (p != null)
                    {
                        object v = p.GetValue(fb);
                        if (v is int[] arr && arr.Length > 0 && arr[0] != 0) return arr[0];
                    }

                    var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f != null)
                    {
                        object v = f.GetValue(fb);
                        if (v is int[] arr && arr.Length > 0 && arr[0] != 0) return arr[0];
                    }
                }
            }
            catch {  }

            return 0;
        }


private int TryGetTransparentTextureId()
{
    try
    {
        if (cachedTransparentFbIdx == int.MinValue)
        {

            cachedTransparentFbIdx = FindEnumFrameBufferIndex(
                "Transparent",
                "Translucent",
                "Transparency",
                "TransparentScene"
            );
        }

        if (cachedTransparentFbIdx < 0) return 0;

        FrameBufferRef fb = capi.Render.FrameBuffers[cachedTransparentFbIdx];
        return GetFrameBufferColorTex0(fb);
    }
    catch
    {
        return 0;
    }
}

private static int GetFrameBufferColorTex0(FrameBufferRef fb)
{
    if (fb == null) return 0;
    try
    {
        var ids = fb.ColorTextureIds;
        if (ids != null && ids.Length > 0) return ids[0];
    }
    catch { }
    return 0;
}


private static int FindEnumFrameBufferIndex(params string[] candidates)
{
    try
    {
        string[] names = Enum.GetNames(typeof(EnumFrameBuffer));
        foreach (string cand in candidates)
        {
            if (string.IsNullOrWhiteSpace(cand)) continue;


            foreach (string n in names)
            {
                if (string.Equals(n, cand, StringComparison.OrdinalIgnoreCase))
                {
                    object v = Enum.Parse(typeof(EnumFrameBuffer), n);
                    return (int)v;
                }
            }


            foreach (string n in names)
            {
                if (n != null && n.IndexOf(cand, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    object v = Enum.Parse(typeof(EnumFrameBuffer), n);
                    return (int)v;
                }
            }
        }
    }
    catch { }

    return -1;
}




        private float SamplePlayerLight01()
        {
            try
            {
                var player = capi.World?.Player;
                if (player?.Entity == null) return 1f;


                var ent = player.Entity;
                BlockPos pos = ent.Pos.AsBlockPos;
                pos.Y = (int)(ent.Pos.Y + ent.LocalEyePos.Y);

                int light = capi.World.BlockAccessor.GetLightLevel(pos, EnumLightLevelType.MaxTimeOfDayLight);
                return GameMath.Clamp(light / 32f, 0f, 1f);
            }
            catch
            {
                return 1f;
            }
        }


        private static float ComputeDarknessIntensity(float light01)
        {

            float t = 1f - SmoothStep01(0.10f, 0.65f, light01);
            t = GameMath.Clamp(t, 0f, 1f);


            return (float)Math.Pow(t, 0.85f);
        }


        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            if (edge1 <= edge0) return x < edge0 ? 0f : 1f;
            float t = GameMath.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static bool SafeBool(Func<bool> fn)
        {
            try { return fn?.Invoke() ?? false; }
            catch { return false; }
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        public void Dispose()
        {
            disposed = true;
        }
    }
}