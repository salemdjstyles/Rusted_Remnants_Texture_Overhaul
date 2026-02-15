// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace RustWalkerMailPerks
{


    public class RustWalkerPerksSystem : ModSystem
    {

        private const int ServerPollMs = 1000;
        private const int ClientApplyMs = 50;


        private const int MaskPacifyPollMs = 200;
        private const long MaskProvokedWindowMs = 60_000;

        private const string AttrMaskProvokedUntilMs = "rw_maskProvokedUntilMs";
        private const string AttrMaskProvokedById = "rw_maskProvokedById";

        private const int HotkeyDebounceMs = 250;


        private const string ClientConfigFilename = "RustWalkerMailPerks.json";


        private const string AttrHasHood = "rw_hasHood";
        private const string AttrHasBody = "rw_hasBody";
        private const string AttrHasLegs = "rw_hasLegs";
        private const string AttrLegsTier = "rw_legsTier";
        private const string AttrHasBoots = "rw_hasBoots";
        private const string AttrHasGauntlets = "rw_hasGauntlets";
        private const string AttrHasMask = "rw_hasMask";
        private const string AttrHasScarf = "rw_hasScarf";
        private const string AttrHasScarfReinf = "rw_hasScarfReinf";


        private const string AttrMiningMomentumUntil = "rw_miningMomentumUntil";
        private const string AttrMiningMomentumBonus = "rw_miningMomentumBonus";
        private const string AttrMiningMomentumStacks = "rw_miningMomentumStacks";


        private const string SrcSpringHeel = "rustwalkermailperks.springheel";
        private const string SrcGreavesStride = "rustwalkermailperks.greavesstride";
        private const string SrcShroud = "rustwalkermailperks.shroud";
        private const string SrcIntimidation = "rustwalkermailperks.intimidation";
        private const string SrcMiningMomentum = "rustwalkermailperks.miningmomentum";


        private const string HotkeyOrePing = "rwferrousecho";
        private const string HotkeyRustSight = "rwrustsight";


        private static readonly AssetLocation OrePingSound = new AssetLocation("rustwalkermail:sounds/ferrous-echo_quiet");

        private ICoreServerAPI sapi;
        private ICoreClientAPI capi;


        private bool rustSightEnabled;


        private IShaderProgram rustVisionProgram;
        private MeshRef rustVisionQuad;
        private RustVisionRenderer rustVisionRenderer;
        private bool rustSightUniformWarned;
        private bool lastClientRustSightActive;


private readonly Dictionary<long, int> origGlowByEntityId = new Dictionary<long, int>();
private readonly HashSet<long> glowTouchedThisTick = new HashSet<long>();
private readonly List<long> restoreGlowScratch = new List<long>();
private readonly Random rustFxRand = new Random();


private class GroundTentacleEmitter
{
    public BlockPos Surface;
    public float AgeSec;
    public float DurationSec;
    public float GrowSec;
    public float HoldSec;
    public float RetractSec;

    public float HeightBlocks;
    public float BaseThickness;
    public float TipThickness;

    public int StrandCount;
    public float StrandRadius;

    public float PhaseA;
    public float PhaseB;
    public float WaveFreq;
    public float WaveSpeed;
    public float WaveAmp;
}

private readonly Dictionary<long, GroundTentacleEmitter> groundTentacles = new Dictionary<long, GroundTentacleEmitter>();
private long lastRustFxUpdateMs;
private float groundMistAccumSec;




    private double lastMistPx = double.NaN;
    private double lastMistPz = double.NaN;
    private float mistIdleSec;
private bool ferrousEchoEnabled;
        private int nextFerrousScanGameSecond;
        private int nextFerrousChimeGameSecond;
        private int nextFerrousMsgGameSecond;
        private OreKind lastFerrousKind = OreKind.None;


        private long nextHotkeyAllowedMs;


        private bool lastClientHasBoots;
        private bool lastClientHasLegs;

        private int lastClientLegsTier = -1;

        private RustWalkerClientConfig clientConfig;


        private bool uniformsCached;
        private bool uniformsBaselineCaptured;
        private readonly Dictionary<string, FieldInfo> uniformFields = new Dictionary<string, FieldInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, PropertyInfo> uniformProps = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> baselineUniforms = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);


        private bool dmgSourceCached;
        private FieldInfo dmgKnockbackField;
        private PropertyInfo dmgKnockbackProp;

        private FieldInfo dmgSourceEntityField;
        private PropertyInfo dmgSourceEntityProp;
        private FieldInfo dmgCauseEntityField;
        private PropertyInfo dmgCauseEntityProp;

        private readonly Random rng = new Random();


        private class RustWalkerClientConfig
        {

            public int ConfigVersion = 5;


            public bool FerrousEchoEnabledByDefault = false;


            public int FerrousEchoScanIntervalGameSeconds = 5;


            public int FerrousEchoMinChimeIntervalGameSeconds = 2;
            public int FerrousEchoMessageCooldownGameSeconds = 5;


            public float FerrousEchoFoundVolume = 0.44f;


            public float RustSightExtraGammaMul = 1.75f;
            public float RustSightBrightnessMul = 1.12f;


            public float RustSightSepiaAdd = 0.45f;
            public float RustSightContrastAdd = 0.10f;
            public float RustSightGlitchAdd = 0.12f;


            public float RustSightMinLightAdd = 0.075f;
            public float RustSightMaxSatMul = 0.85f;


            public float RustSightGammaLevelMul = 1.00f;
            public float RustSightMaxLightAdd = 0.00f;
            public float RustSightMinSatAdd = 0.00f;



            public bool RustSightEntityGlowEnabled = true;
            public int RustSightEntityGlowMax = 220;
            public float RustSightEntityGlowRadius = 28f;
            public bool RustSightGlowOtherPlayers = false;



            public bool RustSightWorldParticlesEnabled = true;
            public int RustSightParticlesPerTick = 24;
            public float RustSightParticleRadius = 12f;
            public float RustSightParticleVerticalRange = 6f;


            public float RustSightGroundMinRadius = 1.75f;
            public float RustSightGroundSpawnBias = 0.85f;



            public float GauntletKnockbackMul = 1.35f;
            public float GreavesMoveSpeedBonusPristine = 0.25f;
            public float GreavesMoveSpeedBonusDamaged = 0.18f;
            public float GreavesMoveSpeedBonusBroken = 0.10f;

            public float GreavesFallDamageMulPristine = 0.00f;
            public float GreavesFallDamageMulDamaged = 0.50f;
            public float GreavesFallDamageMulBroken = 0.75f;



            public bool GauntletMiningMomentumEnabled = true;


            public int GauntletMiningMomentumDurationGameSeconds = 420;

            public int GauntletMiningMomentumMaxStacks = 5;



            public float GauntletMiningMomentumPerStackPristine = 1.00f;
            public float GauntletMiningMomentumPerStackDamaged  = 0.80f;
            public float GauntletMiningMomentumPerStackBroken   = 0.60f;


            public bool GauntletMiningMomentumRequiresPickaxe = true;


            public bool GauntletMiningMomentumShowChat = true;
        }



                public override void StartServerSide(ICoreServerAPI api)
                {
                    sapi = api;


                    LoadConfig(api);


                    api.Event.RegisterGameTickListener(OnServerTick, ServerPollMs);


                    api.Event.RegisterGameTickListener(OnServerMaskPacifyTick, MaskPacifyPollMs);


                    try { api.Event.DidBreakBlock += OnDidBreakBlock; } catch { }


                    TryHookEntityReceiveDamage(api);
                }

        public override void StartClientSide(ICoreClientAPI api)
        {
            capi = api;

            LoadConfig(api);


            ferrousEchoEnabled = clientConfig?.FerrousEchoEnabledByDefault ?? false;
            nextFerrousScanGameSecond = 0;
            nextFerrousChimeGameSecond = 0;
            nextFerrousMsgGameSecond = 0;
            lastFerrousKind = OreKind.None;

            RegisterHotkeys(api);


            api.Event.LevelFinalize += () =>
            {
                TryInitRustVision(api, forceReinit: true);
            };


            api.Event.LeaveWorld += () => { DisposeRustVision(api); ResetRustSightFx(); };
            api.Event.LeftWorld += () => { DisposeRustVision(api); ResetRustSightFx(); };


            api.Event.RegisterGameTickListener(OnClientTick, ClientApplyMs);


            TryHookEntityReceiveDamage(api);


        }

        private void LoadConfig(ICoreAPI api)
        {
            try
            {
                clientConfig = api.LoadModConfig<RustWalkerClientConfig>(ClientConfigFilename);
                if (clientConfig == null) clientConfig = new RustWalkerClientConfig();



                if (clientConfig.RustSightEntityGlowMax == 160) clientConfig.RustSightEntityGlowMax = 220;
                if (Math.Abs(clientConfig.RustSightEntityGlowRadius - 24f) < 0.001f) clientConfig.RustSightEntityGlowRadius = 28f;
                if (clientConfig.RustSightParticlesPerTick == 6) clientConfig.RustSightParticlesPerTick = 8;
                if (Math.Abs(clientConfig.RustSightParticleRadius - 10f) < 0.001f) clientConfig.RustSightParticleRadius = 12f;
                if (Math.Abs(clientConfig.RustSightParticleVerticalRange - 4f) < 0.001f) clientConfig.RustSightParticleVerticalRange = 6f;


                bool oldMomentum =
                    Math.Abs(clientConfig.GauntletMiningMomentumPerStackPristine - 0.02f) < 0.0001f &&
                    Math.Abs(clientConfig.GauntletMiningMomentumPerStackDamaged  - 0.02f) < 0.0001f &&
                    Math.Abs(clientConfig.GauntletMiningMomentumPerStackBroken   - 0.02f) < 0.0001f;

                if (oldMomentum)
                {
                    clientConfig.GauntletMiningMomentumPerStackPristine = 1.00f;
                    clientConfig.GauntletMiningMomentumPerStackDamaged  = 0.80f;
                    clientConfig.GauntletMiningMomentumPerStackBroken   = 0.60f;

                    if (clientConfig.GauntletMiningMomentumDurationGameSeconds == 240)
                        clientConfig.GauntletMiningMomentumDurationGameSeconds = 420;


                    if (clientConfig.GauntletMiningMomentumShowChat == false)
                        clientConfig.GauntletMiningMomentumShowChat = true;
                }

                                if (clientConfig.ConfigVersion < 5)
                {
                    clientConfig.GreavesMoveSpeedBonusPristine = 0.25f;
                    clientConfig.GreavesMoveSpeedBonusDamaged = 0.18f;
                    clientConfig.GreavesMoveSpeedBonusBroken = 0.10f;

                    clientConfig.GreavesFallDamageMulPristine = 0.00f;
                    clientConfig.GreavesFallDamageMulDamaged = 0.50f;
                    clientConfig.GreavesFallDamageMulBroken = 0.75f;

                    clientConfig.ConfigVersion = 5;
                }

                api.StoreModConfig(clientConfig, ClientConfigFilename);
            }
            catch
            {
                clientConfig = new RustWalkerClientConfig();
            }
        }

        private void RegisterHotkeys(ICoreClientAPI api)
        {

            api.Input.RegisterHotKey(
                HotkeyOrePing,
                "RustWalker: Ferrous Echo (toggle)",
                GlKeys.Comma,
                HotkeyType.CharacterControls,
                false, false, false
            );
            api.Input.SetHotKeyHandler(HotkeyOrePing, OnHotkeyOrePing);


            api.Input.RegisterHotKey(
                HotkeyRustSight,
                "RustWalker: RustSight (toggle)",
                GlKeys.N,
                HotkeyType.CharacterControls,
                false, false, false
            );
            api.Input.SetHotKeyHandler(HotkeyRustSight, OnHotkeyRustSight);
        }



        private void TryInitRustVision(ICoreClientAPI api, bool forceReinit = false)
        {

            if (forceReinit)
            {
                DisposeRustVision(api);
            }
            else
            {

                if (rustVisionRenderer != null && rustVisionProgram != null && !rustVisionProgram.Disposed && rustVisionQuad != null)
                {
                    return;
                }
            }

            try

            {


                string[] domains = new[] { "rustwalkermail", "rustwalkermailperks_buildkit", "rustwalkermailperks" };

                (string? text, string? domain) TryLoadText(string relPath)
                {
                    foreach (string dom in domains)
                    {
                        try
                        {
                            var asset = api.Assets.TryGet(new AssetLocation(dom, relPath));
                            if (asset != null)
                            {
                                return (asset.ToText(), dom);
                            }
                        }
                        catch
                        {

                        }
                    }

                    return (null, null);
                }

                var (vshText, vshDom) = TryLoadText("shaders/rustvision.vsh");
                var (fshText, fshDom) = TryLoadText("shaders/rustvision.fsh");

                string vertexCode = vshText ?? RustVisionShaderSources.Vertex;
                string fragmentCode = fshText ?? RustVisionShaderSources.Fragment;

                if (vshText != null && fshText != null)
                {
                    api.Logger.Notification("[RustWalkerMailPerks] RustVision shaders loaded from assets (vsh:{0}, fsh:{1})", vshDom, fshDom);
                }
                else
                {
                    api.Logger.Notification("[RustWalkerMailPerks] RustVision shaders using embedded fallback (missing rustvision.vsh/fsh in assets).");
                }

                rustVisionProgram = api.Shader.NewShaderProgram();
                rustVisionProgram.VertexShader = api.Shader.NewShader(EnumShaderType.VertexShader);
                rustVisionProgram.FragmentShader = api.Shader.NewShader(EnumShaderType.FragmentShader);

                rustVisionProgram.VertexShader.Code = vertexCode;
                rustVisionProgram.FragmentShader.Code = fragmentCode;


                api.Shader.RegisterMemoryShaderProgram("rustvision", rustVisionProgram);
                rustVisionProgram.Compile();


                MeshData quad = QuadMeshUtil.GetQuad();
                rustVisionQuad = api.Render.UploadMesh(quad);

                rustVisionRenderer = new RustVisionRenderer(
                    api,
                    rustVisionProgram,
                    rustVisionQuad,
                    () => rustSightEnabled,
                    () => {
                        var ent = api.World?.Player?.Entity;
                        if (ent == null) return false;


                        return ent.WatchedAttributes.GetBool(AttrHasHood) || ent.WatchedAttributes.GetBool(AttrHasMask);
                    }
                );


                api.Event.RegisterRenderer(rustVisionRenderer, EnumRenderStage.AfterBlit, "rustvision");
            }
            catch (Exception e)
            {
                api.Logger.Error("[RustWalkerMailPerks] RustVision init failed: {0}", e);
            }
        }


        private void DisposeRustVision(ICoreClientAPI api)
        {

            try
            {
                if (rustVisionRenderer != null)
                {
                    api.Event.UnregisterRenderer(rustVisionRenderer, EnumRenderStage.AfterBlit);
                    rustVisionRenderer.Dispose();
                    rustVisionRenderer = null;
                }
            }
            catch {  }

            try
            {
                if (rustVisionQuad != null)
                {
                    rustVisionQuad.Dispose();
                    rustVisionQuad = null;
                }
            }
            catch {  }

            try
            {
                if (rustVisionProgram != null)
                {
                    rustVisionProgram.Dispose();
                    rustVisionProgram = null;
                }
            }
            catch {  }
        }



        private void OnServerTick(float dt)
        {
            if (sapi?.World?.AllOnlinePlayers == null) return;

            long nowGs = GetWorldGameSecond(sapi.World.Calendar);

            foreach (IServerPlayer player in sapi.World.AllOnlinePlayers)
            {
                if (player?.Entity == null) continue;

                GearState gear = ComputeGearState(player);


                int legsTier = -1;
                if (gear.HasLegs)
                {
                    TryGetEquippedRustWalkerLegsTier(player, out legsTier);
                }
                SetWatchedBool(player.Entity, AttrHasHood, gear.HasHood);
                SetWatchedBool(player.Entity, AttrHasBody, gear.HasBody);
                SetWatchedBool(player.Entity, AttrHasLegs, gear.HasLegs);
                SetWatchedInt(player.Entity, AttrLegsTier, legsTier);
                SetWatchedBool(player.Entity, AttrHasBoots, gear.HasBoots);
                SetWatchedBool(player.Entity, AttrHasGauntlets, gear.HasGauntlets);
                SetWatchedBool(player.Entity, AttrHasMask, gear.HasMask);
                SetWatchedBool(player.Entity, AttrHasScarf, gear.HasScarf);
                SetWatchedBool(player.Entity, AttrHasScarfReinf, gear.HasScarfReinf);
                ApplySpringHeel(player.Entity, gear.HasBoots);
                ApplyGreavesStride(player.Entity, gear.HasLegs, legsTier);


                ApplyMiningMomentum(player.Entity as EntityPlayer, gear.HasGauntlets, nowGs);


                ApplyAuraStats(player.Entity, gear.HasMask, gear.HasScarf || gear.HasScarfReinf);


                TryDiscourageNearbyHostiles(player.Entity as EntityPlayer, gear.HasMask, gear.HasScarf || gear.HasScarfReinf);
            }
        }



        private void OnServerMaskPacifyTick(float dt)
        {
            if (sapi?.World?.AllOnlinePlayers == null) return;

            foreach (IServerPlayer player in sapi.World.AllOnlinePlayers)
            {
                EntityPlayer epl = player?.Entity as EntityPlayer;
                if (epl == null) continue;

                bool hasMask = false;
                try { hasMask = epl.WatchedAttributes.GetBool(AttrHasMask); } catch { hasMask = false; }

                if (!hasMask) continue;


                TryDiscourageNearbyHostiles(epl, hasMask: true, hasShroud: false);
            }
        }


        private void TryHookEntityReceiveDamage(ICoreAPI api)
        {




            try
            {
                object evApi = api.Event;
                if (evApi == null) return;

                EventInfo ev = evApi.GetType().GetEvent("OnEntityReceiveDamage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (ev == null) return;


                Delegate del = Delegate.CreateDelegate(ev.EventHandlerType, this, nameof(OnEntityReceiveDamage), false)
                               ?? Delegate.CreateDelegate(ev.EventHandlerType, this, nameof(OnEntityReceiveDamage_NoRef), false);

                if (del == null) return;
                ev.AddEventHandler(evApi, del);
            }
            catch
            {

            }
        }


        private void OnDidBreakBlock(IServerPlayer byPlayer, int oldblockId, BlockSelection blockSel)
        {
            if (sapi == null || byPlayer?.Entity == null) return;

            try
            {
                if (!(clientConfig?.GauntletMiningMomentumEnabled ?? true)) return;

                EntityPlayer plyEnt = byPlayer.Entity as EntityPlayer;
                if (plyEnt == null) return;


                float durFrac;
                bool hasGauntlets = TryGetEquippedRustWalkerGauntletsDurabilityFrac(byPlayer, out durFrac);
                if (!hasGauntlets) return;


                if (clientConfig?.GauntletMiningMomentumRequiresPickaxe ?? true)
                {
                    ItemStack active = byPlayer.InventoryManager?.ActiveHotbarSlot?.Itemstack;
                    EnumTool? tool = active?.Collectible?.Tool;

                    if (!tool.HasValue || tool.Value != EnumTool.Pickaxe)
                    {
                        return;
                    }
                }

                Block b = sapi.World.GetBlock(oldblockId);
                if (b == null) return;
                float perStack = ComputeMiningMomentumPerStack(durFrac);
                if (perStack <= 0f) return;

                int duration = clientConfig?.GauntletMiningMomentumDurationGameSeconds ?? 180;
                if (duration < 1) duration = 1;

                int maxStacks = GetMiningMomentumMaxStacks();

                long nowGs = GetWorldGameSecond(sapi.World.Calendar);

                long prevUntil = plyEnt.WatchedAttributes.GetLong(AttrMiningMomentumUntil, 0);
                long prevStacks = plyEnt.WatchedAttributes.GetLong(AttrMiningMomentumStacks, 0);

                int stacks = (prevUntil > nowGs) ? (int)Math.Min(maxStacks, prevStacks + 1) : 1;
                float totalBonus = perStack * stacks;

                long untilGs = nowGs + duration;

                plyEnt.WatchedAttributes.SetLong(AttrMiningMomentumUntil, untilGs);
                plyEnt.WatchedAttributes.SetLong(AttrMiningMomentumStacks, stacks);
                plyEnt.WatchedAttributes.SetFloat(AttrMiningMomentumBonus, totalBonus);

                plyEnt.WatchedAttributes.MarkPathDirty(AttrMiningMomentumUntil);
                plyEnt.WatchedAttributes.MarkPathDirty(AttrMiningMomentumStacks);
                plyEnt.WatchedAttributes.MarkPathDirty(AttrMiningMomentumBonus);


                if (clientConfig?.GauntletMiningMomentumShowChat ?? false)
                {
                    try
                    {

                        bool reset = !(prevUntil > nowGs);
                        if (reset || stacks != (int)prevStacks)
                        {

                            float mult = 1f + totalBonus;
                            byPlayer.SendMessage(0,
                                $"Tempo: x{stacks}/{maxStacks}  (+{(totalBonus * 100f):0}% | ~{mult:0.##}x)",
                                EnumChatType.Notification);
                        }
                    }
                    catch { }
                }
            }
            catch
            {

            }
        }

        private void ApplyMiningMomentum(EntityPlayer ent, bool hasGauntlets, long nowGs)
        {
            if (ent?.Stats == null || ent.WatchedAttributes == null) return;

            if (!(clientConfig?.GauntletMiningMomentumEnabled ?? true))
            {
                try { ent.Stats.Remove("miningSpeedMul", SrcMiningMomentum); } catch { TrySetOrRemoveStat(ent.Stats, "miningSpeedMul", SrcMiningMomentum, 0f, false); }
                return;
            }

            long untilGs = ent.WatchedAttributes.GetLong(AttrMiningMomentumUntil, 0);
            bool active = hasGauntlets && untilGs > nowGs;


            if (active && (clientConfig?.GauntletMiningMomentumRequiresPickaxe ?? true))
            {
                try
                {
                    IPlayer plr = ent.Player;
                    ItemStack activeStack = plr?.InventoryManager?.ActiveHotbarSlot?.Itemstack;
                    EnumTool? tool = activeStack?.Collectible?.Tool;

                    if (!tool.HasValue || tool.Value != EnumTool.Pickaxe)
                    {
                        active = false;
                    }
                }
                catch
                {
                    active = false;
                }
            }

            float bonus = active ? ent.WatchedAttributes.GetFloat(AttrMiningMomentumBonus, 0f) : 0f;
            if (bonus < 0f) bonus = 0f;

            if (active && bonus > 0f)
            {
                try { ent.Stats.Set("miningSpeedMul", SrcMiningMomentum, bonus, false); } catch { TrySetOrRemoveStat(ent.Stats, "miningSpeedMul", SrcMiningMomentum, bonus, true); }
            }
            else
            {
                try { ent.Stats.Remove("miningSpeedMul", SrcMiningMomentum); } catch { TrySetOrRemoveStat(ent.Stats, "miningSpeedMul", SrcMiningMomentum, 0f, false); }
            }
        }

        private float ComputeMiningMomentumPerStack(float durFrac)
        {
            float pristine = clientConfig?.GauntletMiningMomentumPerStackPristine ?? 0.05f;
            float damaged  = clientConfig?.GauntletMiningMomentumPerStackDamaged  ?? 0.04f;
            float broken   = clientConfig?.GauntletMiningMomentumPerStackBroken   ?? 0.03f;

            if (pristine < 0f) pristine = 0f;
            if (damaged < 0f) damaged = 0f;
            if (broken < 0f) broken = 0f;

            if (durFrac > 0.66f) return pristine;
            if (durFrac > 0.33f) return damaged;
            return broken;
        }

        private int GetMiningMomentumMaxStacks()
        {
            int max = clientConfig?.GauntletMiningMomentumMaxStacks ?? 5;
            if (max < 1) max = 1;
            if (max > 20) max = 20;
            return max;
        }

        private bool TryGetEquippedRustWalkerGauntletsDurabilityFrac(IServerPlayer player, out float frac)
        {
            frac = 1f;

            try
            {
                IInventory inv = player?.InventoryManager?.GetOwnInventory("character");
                if (inv == null) return false;

                foreach (ItemSlot slot in inv)
                {
                    ItemStack stack = slot?.Itemstack;
                    if (stack?.Collectible?.Code == null) continue;

                    string dom = stack.Collectible.Code.Domain ?? string.Empty;
                    string path = stack.Collectible.Code.Path ?? string.Empty;

                    if (!dom.Equals("rustwalkermail", System.StringComparison.OrdinalIgnoreCase)) continue;

                    string p = path.ToLowerInvariant();
                    if (p != "rustwalkergauntlets" && !p.Contains("rustwalkergauntlets")) continue;

                    int max = stack.Collectible.GetMaxDurability(stack);
                    int rem = stack.Collectible.GetRemainingDurability(stack);

                    if (max > 0)
                    {
                        frac = rem / (float)max;
                        if (frac < 0f) frac = 0f;
                        if (frac > 1f) frac = 1f;
                    }
                    else
                    {
                        frac = 1f;
                    }



                    return true;
                }
            }
            catch
            {

            }

            return false;
        }


        private bool TryGetEquippedRustWalkerLegsTier(IServerPlayer player, out int tier)
        {
            tier = 2;

            try
            {
                IInventory inv = player?.InventoryManager?.GetOwnInventory("character");
                if (inv == null) return false;

                foreach (ItemSlot slot in inv)
                {
                    ItemStack stack = slot?.Itemstack;
                    if (stack?.Collectible?.Code == null) continue;

                    string dom = stack.Collectible.Code.Domain ?? string.Empty;
                    string path = stack.Collectible.Code.Path ?? string.Empty;

                    if (!dom.Equals("rustwalkermail", System.StringComparison.OrdinalIgnoreCase)) continue;

                    string p = path.ToLowerInvariant();
                    if (!p.Contains("armor-legs-antique-rustwalker") && !p.Contains("rustwalkergreaves") && !p.Contains("rustwalkergreave")) continue;

                    if (p.Contains("broken")) tier = 0;
                    else if (p.Contains("damaged")) tier = 1;
                    else if (p.Contains("pristine")) tier = 2;
                    else
                    {
                        int max = stack.Collectible.GetMaxDurability(stack);
                        if (max > 0)
                        {
                            if (max <= 650) tier = 0;
                            else if (max <= 950) tier = 1;
                            else tier = 2;
                        }
                        else tier = 2;
                    }

                    return true;
                }
            }
            catch { }

            return false;
        }

        private long GetWorldGameSecond(IGameCalendar cal)
        {
            try
            {
                if (cal != null)
                {
                    double hrs = cal.TotalHours;
                    if (hrs < 0) hrs = 0;
                    return (long)System.Math.Floor(hrs * 3600.0);
                }
            }
            catch { }

            if (sapi?.World != null) return (long)(sapi.World.ElapsedMilliseconds / 1000L);
            return 0;
        }



        private void OnEntityReceiveDamage_NoRef(Entity entity, DamageSource source, float damage)
        {
            try
            {
                float dmg = damage;
                OnEntityReceiveDamage(entity, source, ref dmg);
            }
            catch
            {

            }
        }

        private void OnEntityReceiveDamage(Entity entity, DamageSource source, ref float damage)
        {

            if (entity == null || source == null) return;


            try
            {
                EntityPlayer victim = entity as EntityPlayer;
                if (victim != null)
                {
                    bool hasLegs = victim.WatchedAttributes?.GetBool(AttrHasLegs) ?? false;
                    if (hasLegs && IsFallDamage(source))
                    {
                        int tier = 2;
                        try { tier = victim.WatchedAttributes.GetInt(AttrLegsTier); } catch { tier = 2; }
                        float mul = GetGreavesFallMulForTier(tier);
                        mul = GameMath.Clamp(mul, 0f, 1f);
                        damage *= mul;
                    }
                }
            }
            catch { }




            try
            {
                if (sapi != null)
                {
                    Entity attacker = GetAttackerEntity(source);
                    EntityPlayer attackerPlayer = attacker as EntityPlayer;

                    if (attackerPlayer != null)
                    {
                        bool attackerHasMask = attackerPlayer.WatchedAttributes?.GetBool(AttrHasMask) ?? false;
                        if (attackerHasMask)
                        {
                            EntityAgent victimAgent = entity as EntityAgent;
                            if (victimAgent != null && IsPredatorEntity(victimAgent))
                            {
                                long untilMs = sapi.World.ElapsedMilliseconds + MaskProvokedWindowMs;

                                victimAgent.WatchedAttributes.SetLong(AttrMaskProvokedUntilMs, untilMs);
                                victimAgent.WatchedAttributes.SetLong(AttrMaskProvokedById, attackerPlayer.EntityId);
                                victimAgent.WatchedAttributes.MarkPathDirty(AttrMaskProvokedUntilMs);
                                victimAgent.WatchedAttributes.MarkPathDirty(AttrMaskProvokedById);
                            }
                        }
                    }
                }
            }
            catch { }


            try
            {
                Entity attacker = GetAttackerEntity(source);
                if (attacker == null) return;


                EntityPlayer attackerPlayer = attacker as EntityPlayer;
                if (attackerPlayer == null) return;

                bool hasGauntlets = attackerPlayer.WatchedAttributes?.GetBool(AttrHasGauntlets) ?? false;
                if (!hasGauntlets) return;


                CacheDamageSourceReflection(source);

                float mul = clientConfig?.GauntletKnockbackMul ?? 1.35f;
                if (mul <= 1f) return;

                float kb = GetUniformFloat(source, dmgKnockbackField, dmgKnockbackProp);
                if (kb <= 0f) kb = 0.6f;

                SetUniformFloat(source, dmgKnockbackField, dmgKnockbackProp, kb * mul);
            }
            catch
            {

            }
        }

        private void CacheDamageSourceReflection(DamageSource source)
        {
            if (dmgSourceCached || source == null) return;

            Type t = source.GetType();
            dmgKnockbackField = FindFloatField(t, "KnockbackStrength");
            dmgKnockbackProp = FindFloatProperty(t, "KnockbackStrength");


            dmgSourceEntityField = FindEntityField(t, "SourceEntity");
            dmgSourceEntityProp = FindEntityProperty(t, "SourceEntity");

            dmgCauseEntityField = FindEntityField(t, "CauseEntity");
            dmgCauseEntityProp = FindEntityProperty(t, "CauseEntity");

            dmgSourceCached = true;
        }


        private bool IsFallDamage(DamageSource source)
        {
            if (source == null) return false;

            try
            {

                object tVal = GetFieldOrProp(source, "Type") ?? GetFieldOrProp(source, "DamageType") ?? GetFieldOrProp(source, "type") ?? GetFieldOrProp(source, "damageType");
                if (tVal != null)
                {
                    string s = tVal.ToString().ToLowerInvariant();
                    if (s.Contains("gravity") || s.Contains("fall")) return true;
                }

                object srcVal = GetFieldOrProp(source, "Source") ?? GetFieldOrProp(source, "SourceType") ?? GetFieldOrProp(source, "source");
                if (srcVal != null)
                {
                    string s2 = srcVal.ToString().ToLowerInvariant();
                    if (s2.Contains("gravity") || s2.Contains("fall")) return true;
                }
            }
            catch { }

            return false;
        }

        private object GetFieldOrProp(object obj, string name)
        {
            if (obj == null || string.IsNullOrEmpty(name)) return null;
            try
            {
                Type t = obj.GetType();
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f.GetValue(obj);
                var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.CanRead) return p.GetValue(obj, null);
            }
            catch { }
            return null;
        }

private Entity GetAttackerEntity(DamageSource source)
        {
            if (source == null) return null;

            CacheDamageSourceReflection(source);


            Entity e = GetEntityValue(source, dmgSourceEntityField, dmgSourceEntityProp);
            if (e != null) return e;

            e = GetEntityValue(source, dmgCauseEntityField, dmgCauseEntityProp);
            return e;
        }

        private static Entity GetEntityValue(object obj, FieldInfo field, PropertyInfo prop)
        {
            if (obj == null) return null;

            try
            {
                if (field != null)
                {
                    return field.GetValue(obj) as Entity;
                }

                if (prop != null && prop.CanRead)
                {
                    return prop.GetValue(obj, null) as Entity;
                }
            }
            catch { }

            return null;
        }



        private void OnClientTick(float dt)
        {
            if (capi?.World?.Player?.Entity == null) return;

            EntityPlayer ent = capi.World.Player.Entity;

            bool hasBoots = ent.WatchedAttributes.GetBool(AttrHasBoots);
            bool hasLegs = ent.WatchedAttributes.GetBool(AttrHasLegs);
            int legsTier = 2;
            try { legsTier = ent.WatchedAttributes.GetInt(AttrLegsTier); } catch { legsTier = 2; }
            bool hasHood = ent.WatchedAttributes.GetBool(AttrHasHood);
            bool hasBody = ent.WatchedAttributes.GetBool(AttrHasBody);
            bool hasGauntlets = ent.WatchedAttributes.GetBool(AttrHasGauntlets);


            if (hasBoots != lastClientHasBoots)
            {
                ApplySpringHeel(ent, hasBoots);
                lastClientHasBoots = hasBoots;
            }
            if (hasLegs != lastClientHasLegs || legsTier != lastClientLegsTier)
            {
                ApplyGreavesStride(ent, hasLegs, legsTier);
                lastClientHasLegs = hasLegs;
                lastClientLegsTier = legsTier;
            }


            ApplyMiningMomentum(ent, hasGauntlets, (long)GetWorldGameSecond());


            bool hasHeadGear = false;
            try
            {
                hasHeadGear = ent.WatchedAttributes.GetBool(AttrHasHood) || ent.WatchedAttributes.GetBool(AttrHasMask);
            }
            catch { }

            if (rustSightEnabled && !hasHeadGear)
            {
                rustSightEnabled = false;
                try { capi.ShowChatMessage("RustSight: OFF (head gear removed)"); } catch { }
            }



            UpdateRustSightFx(ent, rustSightEnabled && hasHeadGear, dt);

            TryFerrousEcho(ent, hasBody);
        }


private void UpdateRustSightFx(EntityPlayer player, bool wanted, float dt)
{
    if (capi?.World == null || player == null)
    {
        ResetRustSightFx();
        lastClientRustSightActive = false;
        return;
    }

    bool shaderOk = rustVisionRenderer != null && rustVisionProgram != null && !rustVisionProgram.Disposed;
    bool active = wanted && shaderOk;


    float intensity01 = rustVisionRenderer?.CurrentIntensity01 ?? (active ? 1f : 0f);


    float fxWeight = active ? GameMath.Clamp(0.15f + 0.85f * intensity01, 0f, 1f) : 0f;

    if (!active || fxWeight <= 0.001f)
    {
        if (lastClientRustSightActive)
        {
            ResetRustSightFx();
        }
        lastClientRustSightActive = false;
        return;
    }


    if (clientConfig?.RustSightEntityGlowEnabled ?? true)
    {
        UpdateEntityGlow(player, fxWeight);
    }
    else
    {
        RestoreEntityGlowAll();
    }




    SpawnGroundMist(player, dt, fxWeight);


    if (clientConfig?.RustSightWorldParticlesEnabled ?? true)
    {
        SpawnCanopyDrips(player, fxWeight);
        SpawnAirEmbers(player, fxWeight);
    }
lastClientRustSightActive = true;
}

private void ResetRustSightFx()
{
    RestoreEntityGlowAll();
    glowTouchedThisTick.Clear();

    groundTentacles.Clear();
    lastRustFxUpdateMs = 0;
}

private void RestoreEntityGlowAll()
{
    if (capi?.World == null) { origGlowByEntityId.Clear(); return; }

    var ids = new List<long>(origGlowByEntityId.Keys);
    foreach (long id in ids)
    {
        RestoreEntityGlow(id);
    }
    origGlowByEntityId.Clear();
}

private void RestoreEntityGlow(long entityId)
{
    if (!origGlowByEntityId.TryGetValue(entityId, out int original)) return;
    try
    {
        if (capi?.World?.LoadedEntities != null && capi.World.LoadedEntities.TryGetValue(entityId, out Entity ent))
        {
            if (ent?.Properties?.Client != null)
            {
                ent.Properties.Client.GlowLevel = original;
            }
        }
    }
    catch { }
    origGlowByEntityId.Remove(entityId);
}

private void UpdateEntityGlow(EntityPlayer player, float weight)
{
    if (capi?.World?.LoadedEntities == null) return;

    glowTouchedThisTick.Clear();

    float radius = clientConfig?.RustSightEntityGlowRadius ?? 28f;
    float radiusSq = radius * radius;
    int maxGlow = clientConfig?.RustSightEntityGlowMax ?? 220;
    bool glowOtherPlayers = clientConfig?.RustSightGlowOtherPlayers ?? false;

    foreach (var kvp in capi.World.LoadedEntities)
    {
        Entity ent = kvp.Value;
        if (ent == null) continue;


        if (ent.EntityId == player.EntityId) continue;



        if (ent is EntityPlayer)
        {
            if (!glowOtherPlayers) continue;
        }
        else
        {
            if (!(ent is EntityAgent)) continue;
        }


        double dx = ent.Pos.X - player.Pos.X;
        double dy = ent.Pos.Y - player.Pos.Y;
        double dz = ent.Pos.Z - player.Pos.Z;
        float distSq = (float)(dx * dx + dy * dy + dz * dz);
        if (distSq > radiusSq) continue;

        float dist = (float)Math.Sqrt(distSq);
        float falloff = 1f - GameMath.Clamp(dist / Math.Max(0.001f, radius), 0f, 1f);


        int targetGlow = (int)(maxGlow * weight * (0.55f + 0.45f * falloff));
        targetGlow = GameMath.Clamp(targetGlow, 0, maxGlow);

        glowTouchedThisTick.Add(ent.EntityId);

        try
        {
            if (ent.Properties?.Client == null) continue;


            if (!origGlowByEntityId.ContainsKey(ent.EntityId))
            {
                origGlowByEntityId[ent.EntityId] = ent.Properties.Client.GlowLevel;
            }

            ent.Properties.Client.GlowLevel = targetGlow;
        }
        catch { }
    }


    restoreGlowScratch.Clear();
    foreach (long id in origGlowByEntityId.Keys)
    {
        if (!glowTouchedThisTick.Contains(id)) restoreGlowScratch.Add(id);
    }

    foreach (long id in restoreGlowScratch)
    {
        RestoreEntityGlow(id);
    }
}

private void SpawnRustSightParticles(EntityPlayer player, float dt, float weight)
{
    if (capi?.World == null || capi.World.BlockAccessor == null || player == null) return;


    SpawnGroundMist(player, dt, weight);


    SpawnCanopyDrips(player, weight);


    SpawnAirEmbers(player, weight);
}


private void SpawnGroundMist(EntityPlayer player, float dt, float weight)
{




    if (capi?.World == null || capi.World.BlockAccessor == null) return;


    dt = GameMath.Clamp(dt, 0f, 0.10f);


double px = player.Pos.X;
double py = player.Pos.Y;
double pz = player.Pos.Z;




double dxm = 0, dzm = 0;
float moveSpeed = 0f;
bool moving = true;

if (!double.IsNaN(lastMistPx))
{
    dxm = px - lastMistPx;
    dzm = pz - lastMistPz;
    double dist = Math.Sqrt(dxm * dxm + dzm * dzm);
    moving = dist > 0.03;
    moveSpeed = (float)(dist / Math.Max(dt, 0.001f));
}

lastMistPx = px;
lastMistPz = pz;

if (moving) mistIdleSec = 0f;
else mistIdleSec += dt;

bool deepIdle = mistIdleSec > 2.0f;


double dirx = 0, dirz = 0;
double dlen = Math.Sqrt(dxm * dxm + dzm * dzm);
if (dlen > 0.00001)
{
    dirx = dxm / dlen;
    dirz = dzm / dlen;
}



float basePerSec = (2600f + 1400f * weight) * 1.25f;

float idleScale = deepIdle ? 0.25f : (moving ? 1.00f : 0.55f);


float speedBoost = moving ? (1.0f + 0.45f * GameMath.Clamp(moveSpeed / 4.0f, 0f, 1f)) : 1.0f;

float emitPerSec = basePerSec * idleScale * speedBoost;


groundMistAccumSec += dt * emitPerSec;

int qTotal = (int)groundMistAccumSec;
if (qTotal <= 0) return;


int qClamp = 140;
if (qTotal > qClamp)
{
    qTotal = qClamp;

    groundMistAccumSec = GameMath.Min(groundMistAccumSec, qClamp * 2);
}
else
{
    groundMistAccumSec -= qTotal;
}

int yFeet = (int)Math.Floor(py);
	    if (!IsPlayerNearTerrainSurface(player, yFeet)) return;

        if (!IsPlayerInOpenAir(player, yFeet)) return;

    float t = (float)(capi.World.ElapsedMilliseconds / 1000.0);
    Vec3f drift = new Vec3f(
        0.06f * (float)Math.Sin(t * 0.55f),
        0,
        0.06f * (float)Math.Cos(t * 0.47f)
    );


    if (mistWispProp == null)
    {
        mistWispProp = new SimpleParticleProperties(
            minQuantity: 1f,
            maxQuantity: 1f,
            color: ColorUtil.ToRgba(80, 170, 45, 45),
            minPos: new Vec3d(),
            maxPos: new Vec3d(),
            minVelocity: new Vec3f(-0.02f, 0.001f, -0.02f),
            maxVelocity: new Vec3f(0.02f, 0.01f, 0.02f),
            lifeLength: 1.35f,
            gravityEffect: 0.0f,
            minSize: 0.22f,
            maxSize: 0.62f,
            model: EnumParticleModel.Quad
        );
        mistWispProp.VertexFlags = 255;
        mistWispProp.SelfPropelled = true;
        mistWispProp.Bounciness = 0f;
    }

    SimpleParticleProperties p = mistWispProp;

    float fogScale = GameMath.Clamp(0.85f + 0.65f * weight, 0.85f, 1.45f);
    p.MinSize = 0.22f * fogScale;
    p.MaxSize = 0.62f * fogScale;


    p.LifeLength = 1.10f + 1.40f * weight;


        int a = GameMath.Clamp((int)(65 + 155 * weight), 60, 220);
        float night = GameMath.Clamp(weight, 0f, 1f);
        int rr = (int)GameMath.Lerp(235f, 170f, night);
        int gg = (int)GameMath.Lerp(235f, 45f, night);
        int bb = (int)GameMath.Lerp(235f, 45f, night);
        p.Color = ColorUtil.ToRgba(a, rr, gg, bb);



    p.MinVelocity = new Vec3f(drift.X - 0.015f, 0.001f, drift.Z - 0.015f);
    p.AddVelocity = new Vec3f(0.030f, 0.010f, 0.030f);


    int qInner = (int)(qTotal * (moving ? 0.82f : 0.72f));
    int qOuter = qTotal - qInner;


    int innerAnchors = GameMath.Clamp(2 + qInner / 24, 2, 5);
    int outerAnchors = GameMath.Clamp(3 + qOuter / 30, 3, 7);

    var ba = capi.World.BlockAccessor;


    bool TryFindSurfaceY(double wx, double wz, int yStart, int scanDown, out int ySurface)
    {
        ySurface = 0;

        int bx = (int)Math.Floor(wx);
        int bz = (int)Math.Floor(wz);


        if (ba.GetChunkAtBlockPos(bx, yStart, bz) == null) return false;


        for (int dy = 0; dy <= scanDown; dy++)
        {
            int yy = yStart - dy;
            if (yy < 1) break;

            Block b = ba.GetBlock(bx, yy, bz);
            if (b == null || b.Id == 0) continue;


            if (b.LiquidCode != null)
            {
                ySurface = yy;
                return true;
            }

            bool solidTop = false;
            try
            {
                if (b.SideSolid != null) solidTop = b.SideSolid[BlockFacing.UP.Index];
            }
            catch { }

            if (solidTop)
            {
                ySurface = yy;
                return true;
            }

            Cuboidf[] cboxes = b.CollisionBoxes;
            if (cboxes == null || cboxes.Length == 0) continue;

            float maxY = 0f;
            for (int i = 0; i < cboxes.Length; i++)
            {
                if (cboxes[i].MaxY > maxY) maxY = cboxes[i].MaxY;
            }


            if (maxY < 0.45f) continue;

            ySurface = yy;
            return true;
        }

        return false;
    }

    int yStartScan = (int)Math.Floor(py) + 2;
    int scanDown = 14;


if (deepIdle)
{
    int ringAnchors = 6;
    int remaining = qTotal;
    float ringR = 3.0f;

    for (int i = 0; i < ringAnchors; i++)
    {
        double angBase = (t * 0.55) + i * (GameMath.TWOPI / ringAnchors);
        double ang = angBase + (rustFxRand.NextDouble() * 2 - 1) * 0.18;
        double rad = ringR + (rustFxRand.NextDouble() * 2 - 1) * 0.25;

        double backShift = 0;
double sideShift = 0;

if (moving && dlen > 0.00001)
{

    double trail = 1.6 + 2.6 * GameMath.Clamp(moveSpeed / 4.0f, 0f, 1f);
    backShift = rustFxRand.NextDouble() * trail;
    sideShift = (rustFxRand.NextDouble() * 2 - 1) * 0.65;
}


double ax = px - dirx * backShift + (-dirz) * sideShift + Math.Cos(ang) * rad;
double az = pz - dirz * backShift + (dirx) * sideShift + Math.Sin(ang) * rad;

        if (!TryFindSurfaceY(ax, az, yStartScan, scanDown, out int ySurf)) continue;
        if (yFeet - ySurf > 2) continue;

        double yBase = ySurf + 1.02;

        p.MinPos = new Vec3d(ax - 0.55, yBase, az - 0.55);
        p.AddPos = new Vec3d(1.10, 0.14, 1.10);


        Vec3f tang = new Vec3f(
            (float)(-Math.Sin(ang) * 0.030f),
            0.001f,
            (float)(Math.Cos(ang) * 0.030f)
        );

        p.MinVelocity = new Vec3f(drift.X + tang.X - 0.012f, 0.001f, drift.Z + tang.Z - 0.012f);
        p.AddVelocity = new Vec3f(0.024f, 0.010f, 0.024f);

        int left = ringAnchors - i;
        int qThis = Math.Max(1, remaining / Math.Max(1, left));
        remaining -= qThis;

        p.MinQuantity = qThis;
        p.AddQuantity = Math.Max(0, (int)(qThis * 0.15f));

        capi.World.SpawnParticles(p);
    }

    return;
}



    int innerRemaining = qInner;
    for (int i = 0; i < innerAnchors; i++)
    {
        double u = rustFxRand.NextDouble();
        double rad = Math.Pow(u, 1.55) * 2.4;
        double ang = rustFxRand.NextDouble() * GameMath.TWOPI;

        double ax = px + Math.Cos(ang) * rad;
        double az = pz + Math.Sin(ang) * rad;

        if (!TryFindSurfaceY(ax, az, yStartScan, scanDown, out int ySurf))
        {
            continue;
        }


        if (yFeet - ySurf > 2) continue;

        double yBase = ySurf + 1.02;


        p.MinPos = new Vec3d(ax - 0.55, yBase, az - 0.55);
        p.AddPos = new Vec3d(1.10, 0.14, 1.10);

        int anchorsLeft = innerAnchors - i;
        int qThis = Math.Max(1, innerRemaining / anchorsLeft);
        innerRemaining -= qThis;

        p.MinQuantity = qThis;
        p.AddQuantity = Math.Max(0, (int)(qThis * 0.20f));

        capi.World.SpawnParticles(p);
    }


    int outerRemaining = qOuter;
    for (int i = 0; i < outerAnchors; i++)
    {
        double u = rustFxRand.NextDouble();
        double rad = Math.Sqrt(u) * 6.0;
        double ang = rustFxRand.NextDouble() * GameMath.TWOPI;

        double backShift = 0;
        double sideShift = 0;

        if (moving && dlen > 0.00001)
        {
            double trail = 2.2 + 3.2 * GameMath.Clamp(moveSpeed / 4.0f, 0f, 1f);
            backShift = rustFxRand.NextDouble() * trail;
            sideShift = (rustFxRand.NextDouble() * 2 - 1) * 0.95;
        }

        double ax = px - dirx * backShift + (-dirz) * sideShift + Math.Cos(ang) * rad;
        double az = pz - dirz * backShift + (dirx) * sideShift + Math.Sin(ang) * rad;

        if (!TryFindSurfaceY(ax, az, yStartScan, scanDown, out int ySurf))
        {
            continue;
        }

        if (yFeet - ySurf > 2) continue;

        double yBase = ySurf + 1.02;

        p.MinPos = new Vec3d(ax - 0.60, yBase, az - 0.60);
        p.AddPos = new Vec3d(1.20, 0.14, 1.20);

        int anchorsLeft = outerAnchors - i;
        int qThis = (outerRemaining > 0) ? Math.Max(0, outerRemaining / anchorsLeft) : 0;
        outerRemaining -= qThis;
        if (qThis <= 0) continue;

        p.MinQuantity = qThis;
        p.AddQuantity = Math.Max(0, (int)(qThis * 0.20f));

        capi.World.SpawnParticles(p);
    }
}


	private int TryGetTerrainHeightAt(int x, int z)
	{
	    try
	    {
	        if (capi?.World?.BlockAccessor == null) return int.MinValue;
	        var ba = capi.World.BlockAccessor;
	        var t = ba.GetType();

	        if (miGetTerrainHeight == null)
	        {
	            miGetTerrainHeight = t.GetMethod("GetTerrainMapheightAt", new[] { typeof(int), typeof(int) });
	            if (miGetTerrainHeight == null) miGetTerrainHeight = t.GetMethod("GetTerrainMapHeightAt", new[] { typeof(int), typeof(int) });
	            if (miGetTerrainHeight == null) miGetTerrainHeight = t.GetMethod("GetTerrainHeightAt", new[] { typeof(int), typeof(int) });
	        }

	        if (miGetTerrainHeight != null)
	        {
	            object v = miGetTerrainHeight.Invoke(ba, new object[] { x, z });
	            if (v is int iv) return iv;
	        }
	    }
	    catch { }

	    return int.MinValue;
	}

	private bool IsPlayerNearTerrainSurface(EntityPlayer player, int yFeet)
	{
	    if (player == null) return false;

	    int x = (int)Math.Floor(player.Pos.X);
	    int z = (int)Math.Floor(player.Pos.Z);

	    int terrainY = TryGetTerrainHeightAt(x, z);
	    if (terrainY == int.MinValue)
	    {

	        return true;
	    }


	    return yFeet >= terrainY - 1;
	}


private long openSkyLastCheckMs = -999999;
private int openSkyLastX, openSkyLastY, openSkyLastZ;
private bool openSkyLastOk = false;

private bool IsPlayerInOpenAir(EntityPlayer player, int yFeet)
{
    if (player == null) return false;
    if (capi?.World?.BlockAccessor == null) return false;

    int x = (int)Math.Floor(player.Pos.X);
    int z = (int)Math.Floor(player.Pos.Z);
    int yHead = yFeet + 2;

    long now = capi.World.ElapsedMilliseconds;


    if (now - openSkyLastCheckMs < 250 && x == openSkyLastX && z == openSkyLastZ && yHead == openSkyLastY)
    {
        return openSkyLastOk;
    }

    openSkyLastCheckMs = now;
    openSkyLastX = x; openSkyLastZ = z; openSkyLastY = yHead;

    openSkyLastOk = ColumnAboveIsOpenAirOrCanopy(x, yHead, z);
    return openSkyLastOk;
}

private bool ColumnAboveIsOpenAirOrCanopy(int x, int yHead, int z)
{
    var ba = capi.World.BlockAccessor;



    const int maxScan = 48;

    for (int dy = 1; dy <= maxScan; dy++)
    {
        Block b = ba.GetBlock(x, yHead + dy, z);
        if (b == null) return false;

        if (b.Id == 0) continue;

        if (IsAllowedCanopyBlock(b)) continue;

        return false;
    }

    return true;
}

private bool IsAllowedCanopyBlock(Block b)
{
    try
    {
        if (b == null) return false;
        if (b.Id == 0) return true;

        EnumBlockMaterial mat = (EnumBlockMaterial)b.BlockMaterial;


        if (mat == EnumBlockMaterial.Leaves || mat == EnumBlockMaterial.Plant) return true;


        string path = b.Code?.Path ?? "";
        path = path.ToLowerInvariant();

        if (path.Contains("leaf") || path.Contains("leaves")) return true;
        if (path.Contains("branch") || path.Contains("twig")) return true;

        return false;
    }
    catch
    {
        return false;
    }
}

private void SpawnCanopyDrips(EntityPlayer player, float weight)
{
    if (capi?.World?.BlockAccessor == null) return;


    float t = (float)(capi.World.ElapsedMilliseconds / 1000.0);


    float pulse = 0.95f + 0.05f * (float)Math.Sin(t * 0.45f);

    int radius = (int)(14 + 10 * weight);
    int emittersPerTick = (int)((28 + 44 * weight) * pulse);
    int searchTries = 26;


    float dripChance = 0.55f + 0.25f * weight;

    BlockPos center = player.Pos.AsBlockPos;


    var used = new HashSet<long>();

    for (int eIdx = 0; eIdx < emittersPerTick; eIdx++)
    {
        BlockPos leaf = FindFoliageAround(center, radius, -2, radius + 7, searchTries);
        if (leaf == null) continue;

        long k = (((long)leaf.X) << 40) ^ (((long)leaf.Y) << 20) ^ (uint)leaf.Z;
        if (!used.Add(k)) continue;

        if (rustFxRand.NextDouble() > dripChance) continue;

        Vec3d dripStart = new Vec3d(leaf.X + 0.5, leaf.Y + 0.10, leaf.Z + 0.5);


        dripStart.X += (rustFxRand.NextDouble() * 2 - 1) * 0.48;
        dripStart.Z += (rustFxRand.NextDouble() * 2 - 1) * 0.48;

        SpawnDecayDrip(dripStart, weight);
    }
}

private SimpleParticleProperties emberProp;
private SimpleParticleProperties mistCarpetProp;
private SimpleParticleProperties mistWispProp;


	private System.Reflection.MethodInfo miGetTerrainHeight;

    private System.Reflection.MethodInfo miGetLightLevelSun;
    private object enumOnlySunLight;
    private bool lightRefCached;

private int rustFogCarpetRadius = 15;
private int rustFogCarpetRadiusCached = -1;
private int[] rustFogCarpetDx;
private int[] rustFogCarpetDz;
private int rustFogCarpetCursor = 0;
private float rustFogCarpetEmitAccum = 0f;

private void EnsureRustFogCarpetOffsets(int radius)
{
    if (radius <= 0) radius = 1;

    if (rustFogCarpetRadiusCached == radius && rustFogCarpetDx != null && rustFogCarpetDx.Length > 0) return;

    int r2 = radius * radius;
    int count = 0;

    for (int dx = -radius; dx <= radius; dx++)
    {
        for (int dz = -radius; dz <= radius; dz++)
        {
            if (dx * dx + dz * dz <= r2) count++;
        }
    }

    rustFogCarpetDx = new int[count];
    rustFogCarpetDz = new int[count];

    int k = 0;
    for (int dx = -radius; dx <= radius; dx++)
    {
        for (int dz = -radius; dz <= radius; dz++)
        {
            if (dx * dx + dz * dz > r2) continue;
            rustFogCarpetDx[k] = dx;
            rustFogCarpetDz[k] = dz;
            k++;
        }
    }


    for (int i = count - 1; i > 0; i--)
    {
        int j = rustFxRand.Next(i + 1);

        int tdx = rustFogCarpetDx[i];
        rustFogCarpetDx[i] = rustFogCarpetDx[j];
        rustFogCarpetDx[j] = tdx;

        int tdz = rustFogCarpetDz[i];
        rustFogCarpetDz[i] = rustFogCarpetDz[j];
        rustFogCarpetDz[j] = tdz;
    }

    rustFogCarpetCursor = 0;
    rustFogCarpetEmitAccum = 0f;
    rustFogCarpetRadiusCached = radius;
}

private void SpawnAirEmbers(EntityPlayer player, float weight)
{
    if (capi?.World == null) return;


    int count = (int)(1 + 2 * weight);
    if (rustFxRand.NextDouble() > 0.70) count += 1;

    if (emberProp == null)
    {
        emberProp = new SimpleParticleProperties(
            minQuantity: 1f,
            maxQuantity: 1f,
            color: ColorUtil.ToRgba(110, 255, 130, 45),
            minPos: new Vec3d(),
            maxPos: new Vec3d(),
            minVelocity: new Vec3f(-0.05f, 0.02f, -0.05f),
            maxVelocity: new Vec3f(0.05f, 0.10f, 0.05f),
            lifeLength: 2.8f,
            gravityEffect: -0.05f,
            minSize: 0.05f,
            maxSize: 0.12f,
            model: EnumParticleModel.Quad
        );
        emberProp.VertexFlags = 255;
        emberProp.SelfPropelled = true;
        emberProp.Bounciness = 0f;
    }

    Vec3d p = player.Pos.XYZ.AddCopy(0, 0.9, 0);
    float r = 6.5f + 6.5f * weight;

    for (int i = 0; i < count; i++)
    {
        var prop = emberProp;
        double ox = (rustFxRand.NextDouble() * 2 - 1) * r;
        double oz = (rustFxRand.NextDouble() * 2 - 1) * r;
        double oy = (rustFxRand.NextDouble() * 2 - 1) * 1.6;

        prop.MinPos = p.AddCopy(ox, oy, oz);
        prop.AddPos = new Vec3d(0, 0, 0);


        prop.MinSize = 0.05f * (0.75f + 0.55f * weight);
        prop.MaxSize = 0.12f * (0.75f + 0.55f * weight);

        capi.World.SpawnParticles(prop);
    }
}

private long GroundKey(BlockPos p)
{
    return ((long)p.X << 42) ^ ((long)p.Y << 21) ^ (long)p.Z;
}

private void UpdateGroundTentacles(EntityPlayer player, float dt, float weight)
{
    if (capi?.World?.BlockAccessor == null || player == null) return;


    List<long> remove = null;

    foreach (var kv in groundTentacles)
    {
        var e = kv.Value;
        e.AgeSec += dt;

        if (e.AgeSec >= e.DurationSec)
        {
            (remove ??= new List<long>()).Add(kv.Key);
            continue;
        }

        RenderGroundTentacle(e, weight);
    }

    if (remove != null)
    {
        foreach (var k in remove) groundTentacles.Remove(k);
    }



    int maxActive = (int)(3 + 4 * weight);
    if (groundTentacles.Count >= maxActive) return;

    int tries = (int)(2 + 3 * weight);
    int searchRadius = (int)(7 + 6 * weight);

    BlockPos center = player.Pos.AsBlockPos;

    for (int i = 0; i < tries && groundTentacles.Count < maxActive; i++)
    {
        int dx = rustFxRand.Next(-searchRadius, searchRadius + 1);
        int dz = rustFxRand.Next(-searchRadius, searchRadius + 1);

        BlockPos probe = new BlockPos(center.X + dx, center.Y + 2, center.Z + dz);
        BlockPos surface = FindSurfaceBelow(probe, 18);
        if (surface == null) continue;

        Block b = capi.World.BlockAccessor.GetBlock(surface);
        if (!IsAllowedGroundDustBlock(b)) continue;

        long key = GroundKey(surface);
        if (groundTentacles.ContainsKey(key)) continue;

        var e = new GroundTentacleEmitter();
        e.Surface = surface;
        e.AgeSec = 0f;


        e.GrowSec = 1.25f + (float)rustFxRand.NextDouble() * 0.65f;
        e.HoldSec = 1.20f + (float)rustFxRand.NextDouble() * 1.05f;
        e.RetractSec = 1.00f + (float)rustFxRand.NextDouble() * 0.75f;
        e.DurationSec = e.GrowSec + e.HoldSec + e.RetractSec;


        e.HeightBlocks = 0.95f + (float)rustFxRand.NextDouble() * 0.10f;
        e.BaseThickness = (0.42f + (float)rustFxRand.NextDouble() * 0.20f) * 0.50f;
        e.TipThickness = (0.05f + (float)rustFxRand.NextDouble() * 0.04f) * 0.50f;


        e.StrandCount = 3 + rustFxRand.Next(0, 3);
        e.StrandRadius = 0.20f + 0.14f * (float)rustFxRand.NextDouble();

        e.PhaseA = (float)(rustFxRand.NextDouble() * Math.PI * 2.0);
        e.PhaseB = (float)(rustFxRand.NextDouble() * Math.PI * 2.0);


        e.WaveFreq = 1.25f + 0.60f * (float)rustFxRand.NextDouble();
        e.WaveSpeed = 1.05f + 0.70f * (float)rustFxRand.NextDouble();
        e.WaveAmp = 0.11f + 0.07f * (float)rustFxRand.NextDouble();

        groundTentacles[key] = e;
    }
}

private SimpleParticleProperties tentacleProp;
private void RenderGroundTentacle(GroundTentacleEmitter e, float weight)
{
    if (capi?.World == null) return;


    float age = e.AgeSec;
    float visible01;
    if (age < e.GrowSec)
    {
        float x = GameMath.Clamp(age / Math.Max(0.001f, e.GrowSec), 0f, 1f);
        visible01 = x * x * (3f - 2f * x);
    }
    else if (age < e.GrowSec + e.HoldSec)
    {
        visible01 = 1f;
    }
    else
    {
        float x = GameMath.Clamp((age - (e.GrowSec + e.HoldSec)) / Math.Max(0.001f, e.RetractSec), 0f, 1f);

        float s = x * x * (3f - 2f * x);
        visible01 = 1f - s;
    }


    if (visible01 <= 0.02f) return;

    if (tentacleProp == null)
    {
        tentacleProp = new SimpleParticleProperties(
            minQuantity: 1f,
            maxQuantity: 1f,
            color: ColorUtil.ToRgba(180, 150, 79, 34),
            minPos: new Vec3d(),
            maxPos: new Vec3d(),
            minVelocity: new Vec3f(0, 0, 0),
            maxVelocity: new Vec3f(0, 0, 0),
            lifeLength: 0.75f,
            gravityEffect: 0.0f,
            minSize: 0.08f,
            maxSize: 0.12f,
            model: EnumParticleModel.Quad
        );
        tentacleProp.VertexFlags = 255;
        tentacleProp.SelfPropelled = false;
        tentacleProp.Bounciness = 0f;
    }


    Vec3d basePos = new Vec3d(e.Surface.X + 0.5, e.Surface.Y + 1.02, e.Surface.Z + 0.5);

    float time = (float)(capi.World.ElapsedMilliseconds / 1000.0);


    for (int sIdx = 0; sIdx < e.StrandCount; sIdx++)
    {
        float ang = (float)(sIdx * (Math.PI * 2.0 / Math.Max(1, e.StrandCount))) + e.PhaseB;
        double sx = Math.Cos(ang) * e.StrandRadius;
        double sz = Math.Sin(ang) * e.StrandRadius;


        int segs = 18;
        float maxH = e.HeightBlocks * visible01;

        for (int i = 0; i < segs; i++)
        {
            float u = i / Math.Max(1f, segs - 1f);
            float h = u * maxH;


            float tipMotion = (float)Math.Pow(u, 0.85f);


            float wave = (float)Math.Sin((time * e.WaveSpeed) + e.PhaseA + u * e.WaveFreq * 6.28318f);
            float wave2 = (float)Math.Cos((time * (e.WaveSpeed * 0.83f)) + e.PhaseB + u * (e.WaveFreq * 0.71f) * 6.28318f);

            float amp = e.WaveAmp * (0.25f + 0.90f * tipMotion);
            double ox = sx + wave * amp;
            double oz = sz + wave2 * amp;


            float thick = GameMath.Lerp(e.BaseThickness, e.TipThickness, u);

            thick *= 0.92f + 0.08f * (float)Math.Sin(time * 2.0f + e.PhaseA + u * 3.0f);

            var prop = tentacleProp;
            prop.MinPos = basePos.AddCopy(ox, h, oz);
            prop.AddPos = new Vec3d(0, 0, 0);
            prop.MinSize = thick * 0.85f;
            prop.MaxSize = thick * 1.20f;


            int a = (int)(220 * (0.70f + 0.30f * (1f - u)));
            int rr = 200;
            int gg = 105;
            int bb = 45;
            prop.Color = ColorUtil.ToRgba(a, rr, gg, bb);


            prop.LifeLength = 0.70f;

            capi.World.SpawnParticles(prop);
        }
    }
}


private void SpawnAirMote(Vec3d pos, float weight)
{

    int a = (int)(140 + 95 * weight);
    int color = ColorUtil.ToRgba(GameMath.Clamp(a, 0, 255), 255, 235, 210);

    float sizeMin = 0.14f;
    float sizeMax = 0.48f + 0.16f * weight;

    capi.World.SpawnParticles(new SimpleParticleProperties()
    {
        MinPos = new Vec3d(pos.X - 0.18, pos.Y - 0.18, pos.Z - 0.18),
        AddPos = new Vec3d(0.36, 0.36, 0.36),
        MinVelocity = new Vec3f(-0.02f, -0.005f, -0.02f),
        AddVelocity = new Vec3f(0.04f, 0.02f, 0.04f),
        LifeLength = 1.1f + 1.3f * weight,
        MinQuantity = 1,
        ParticleModel = EnumParticleModel.Cube,
        Color = color,
        MinSize = sizeMin,
        MaxSize = sizeMax,
        GravityEffect = 0.08f,
        WindAffectednes = 0.85f,
        ShouldDieInLiquid = true,
        WithTerrainCollision = false
    });
}

private bool TrySpawnGroundDust(double x, double yBase, double z, float weight)
{

if (capi == null || capi.World == null || capi.World.BlockAccessor == null) return false;


BlockPos probe = new BlockPos((int)Math.Floor(x), (int)Math.Floor(yBase) + 1, (int)Math.Floor(z));
BlockPos surface = FindSurfaceBelow(probe, 14);
if (surface == null) return false;

Block b = capi.World.BlockAccessor.GetBlock(surface);
if (!IsAllowedGroundDustBlock(b)) return false;


Vec3d basePos = new Vec3d(surface.X + 0.5, surface.Y + 1.01, surface.Z + 0.5);


int segments = 96 + (int)Math.Round(24 * weight);
double segStep = 0.010;


int rr = 200, gg = 105, bb = 45;
int aBase = (int)(170 + 70 * weight);


int ribbonCount = 6;
double baseJitter = 0.055;
double wobAmp = 0.010;

for (int r = 0; r < ribbonCount; r++)
{
    double baseOx = (rustFxRand.NextDouble() * 2 - 1) * baseJitter;
    double baseOz = (rustFxRand.NextDouble() * 2 - 1) * baseJitter;
    double phase = rustFxRand.NextDouble() * Math.PI * 2.0;

    for (int i = 0; i < segments; i++)
    {
        float t = segments <= 1 ? 0f : (float)i / (segments - 1);


        int a = (int)(aBase * (1.0 - 0.92 * t));
        a = GameMath.Clamp(a, 0, 255);
        int color = ColorUtil.ToRgba(a, rr, gg, bb);


        float taper = 1.0f - 0.70f * t;
        float minSize = (float)(0.045 + 0.018 * weight) * taper;
        float maxSize = (float)(0.110 + 0.035 * weight) * taper;



        Vec3f minVel = new Vec3f(-0.0012f, 0.0060f, -0.0012f);
        Vec3f addVel = new Vec3f(0.0024f, (float)(0.0100 + 0.0060 * weight), 0.0024f);

        float life = (float)(1.75 + 0.95 * weight - 0.65 * t);
        life = GameMath.Clamp(life, 0.85f, 2.75f);

        double wobX = Math.Sin(i * 0.90 + phase) * wobAmp;
        double wobZ = Math.Cos(i * 0.78 + phase) * wobAmp;

        Vec3d p = new Vec3d(
            basePos.X + baseOx + wobX,
            basePos.Y + i * segStep,
            basePos.Z + baseOz + wobZ
        );

        SimpleParticleProperties props = new SimpleParticleProperties()
        {
            MinQuantity = 1,
            AddQuantity = 0,
            Color = color,
            MinPos = p,
            AddPos = new Vec3d(0, 0, 0),
            MinVelocity = minVel,
            AddVelocity = addVel,
            LifeLength = life,
            GravityEffect = 0f,
            MinSize = minSize,
            MaxSize = maxSize,
            ParticleModel = EnumParticleModel.Quad,
            WithTerrainCollision = false,
            WindAffectednes = 0f,


            Bounciness = 0f,
            SelfPropelled = false
        };

        capi.World.SpawnParticles(props);
    }
}

    return true;
}


private bool TrySpawnCanopyDrip(double x, double yBase, double z, float weight)
{



    if (capi?.World?.BlockAccessor == null) return false;

    int bx = (int)Math.Floor(x);
    int bz = (int)Math.Floor(z);
    int by = (int)Math.Floor(yBase) + 2;



    BlockPos found = FindFoliageAround(new BlockPos(bx, by, bz), 7, 0, 10);
    if (found == null) return false;


    Vec3d pos = new Vec3d(found.X + 0.10, found.Y - 0.06, found.Z + 0.10);
    SpawnDecayDrip(pos, weight);
    return true;
}

private void SpawnDecayDrip(Vec3d pos, float weight)
{
    if (capi?.World == null) return;


    int rr = 255, gg = 120, bb = 35;
    int a = (int)(235 + 20 * weight);
    int color = ColorUtil.ToRgba(GameMath.Clamp(a, 0, 255), rr, gg, bb);


    float minSize = 0.18f + 0.10f * weight;
    float maxSize = 0.34f + 0.22f * weight;


    Vec3f minVel = new Vec3f(-0.02f, -0.85f - 0.45f * weight, -0.02f);
    Vec3f addVel = new Vec3f(0.04f,  -0.35f - 0.25f * weight, 0.04f);

    float life = 1.05f + 0.40f * weight;

    SimpleParticleProperties props = new SimpleParticleProperties()
    {
        MinQuantity = 1,
        AddQuantity = 0,
        Color = color,
        MinPos = pos,
        AddPos = new Vec3d(0, 0, 0),
        MinVelocity = minVel,
        AddVelocity = addVel,
        LifeLength = life,
        GravityEffect = 1.10f,
        MinSize = minSize,
        MaxSize = maxSize,
        ParticleModel = EnumParticleModel.Quad,
        WithTerrainCollision = true,
        WindAffectednes = 0.05f,
        Bounciness = 0.05f,
        SelfPropelled = false
    };

    capi.World.SpawnParticles(props);
}


private bool TrySpawnFoliageAsh(double x, double yBase, double z, float weight)
{

    if (capi?.World?.BlockAccessor == null) return false;

    int bx = (int)Math.Floor(x);
    int bz = (int)Math.Floor(z);

    int by = (int)Math.Floor(yBase) + 1;


    BlockPos found = FindFoliageAround(new BlockPos(bx, by, bz), 6, -2, 3, 28);
    if (found == null) return false;

    Vec3d pos = new Vec3d(found.X + 0.15, found.Y + 0.15, found.Z + 0.15);

    int a = (int)(135 + 75 * weight);
    int color = ColorUtil.ToRgba(GameMath.Clamp(a, 0, 255), 255, 235, 210);

    capi.World.SpawnParticles(new SimpleParticleProperties()
    {
        MinPos = pos,
        AddPos = new Vec3d(0.85, 0.85, 0.85),
        MinVelocity = new Vec3f(-0.03f, -0.015f, -0.03f),
        AddVelocity = new Vec3f(0.06f, 0.025f, 0.06f),
        LifeLength = 1.1f + 1.5f * weight,
        MinQuantity = 1,
        ParticleModel = EnumParticleModel.Cube,
        Color = color,
        MinSize = 0.14f,
        MaxSize = 0.55f + 0.18f * weight,
        GravityEffect = 0.14f,
        WindAffectednes = 0.95f,
        ShouldDieInLiquid = true,
        WithTerrainCollision = false
    });

    return true;
}

private bool IsAllowedGroundDustBlock(Block b)
{
    if (b?.Code == null) return false;

    string path = b.Code.Path ?? "";


    if (path.Contains("water") || path.Contains("lava")) return false;
    if (path.Contains("farmland") || path.Contains("tilled")) return false;


    if (path.Contains("forestfloor") || path.Contains("humus") || path.Contains("topsoil"))
    {

        if (path.Contains("compost") || path.Contains("high")) return false;
        return true;
    }


    if (path.StartsWith("soil-"))
    {
        if (path.StartsWith("soil-compost") || path.StartsWith("soil-high")) return false;
        return true;
    }


    if (path.Contains("gravel") || path.Contains("sand") || path.Contains("stone") || path.Contains("rock") || path.Contains("path") || path.Contains("mud") || path.Contains("clay") || path.Contains("peat") || path.Contains("moss"))
    {
        return true;
    }

    return false;
}



    private BlockPos FindSurfaceBelow(int x, int z, int startY, int maxDown)
    {
        return FindSurfaceBelow(new BlockPos(x, startY, z), maxDown);
    }
private BlockPos FindSurfaceBelow(BlockPos start, int maxDown)
{
    if (capi?.World?.BlockAccessor == null) return null;

    BlockPos p = new BlockPos(start.X, start.Y, start.Z);
    for (int i = 0; i < maxDown; i++)
    {
        Block b = capi.World.BlockAccessor.GetBlock(p);

        if (b != null && b.Id != 0 && b.Code != null && b.Code.Path != "air")
        {

            if (IsSurfaceClutter(b))
            {
                p.Y--;
                continue;
            }

            return p;
        }
        p.Y--;
    }
    return null;
}

private bool IsSurfaceClutter(Block b)
{
    if (b?.Code == null) return true;
    string path = b.Code.Path ?? "";

    if (path.StartsWith("soil-") || path.Contains("forestfloor") || path.Contains("topsoil") || path.Contains("humus")) return false;

if (path == "air") return true;



    if (path.Contains("tallgrass") || path.Contains("grass") || path.Contains("flower") || path.Contains("plant") || path.Contains("fern")) return true;
    if (path.Contains("bush") || path.Contains("shrub")) return true;
    if (path.Contains("mushroom") || path.Contains("lichen") || path.Contains("ivy") || path.Contains("vine")) return true;
    if (path.Contains("leaves") || path.Contains("leaf") || path.Contains("branch") || path.Contains("twig")) return true;
    if (path.Contains("snowlayer") || path.Contains("snow-layer")) return true;

    return false;
}

private BlockPos FindFoliageAround(BlockPos start, int radius)
{

    return FindFoliageAround(start, radius, -2, radius + 1, 24);
}

private BlockPos FindFoliageAround(BlockPos start, int radius, int minDy, int maxDy, int tries = 24)
{
    if (capi?.World?.BlockAccessor == null) return null;



    for (int i = 0; i < tries; i++)
    {
        int dx = rustFxRand.Next(-radius, radius + 1);
        int dy = rustFxRand.Next(minDy, maxDy + 1);
        int dz = rustFxRand.Next(-radius, radius + 1);

        BlockPos p = new BlockPos(start.X + dx, start.Y + dy, start.Z + dz);
        Block b = capi.World.BlockAccessor.GetBlock(p);
        if (b?.Code == null) continue;

        if (IsFoliageOrMossyWood(b))
        {
            return p;
        }
    }

    return null;
}

private bool IsFoliageOrMossyWood(Block b)
{
    if (b?.Code == null) return false;
    string path = b.Code.Path ?? "";


    if (path.Contains("leaf") || path.Contains("leaves") || path.Contains("foliage") || path.Contains("bush") || path.Contains("shrub") || path.Contains("branch") || path.Contains("twig") || path.Contains("ivy") || path.Contains("vine") || path.Contains("fern") || path.Contains("moss") || path.Contains("lichen"))
    {
        return true;
    }


    if (path.Contains("log") && (path.Contains("moss") || path.Contains("resin") || path.Contains("rot") || path.Contains("fungus")))
    {
        return true;
    }

    return false;
}

        private bool OnHotkeyOrePing(KeyCombination comb)
        {
            if (capi?.World?.Player?.Entity == null) return true;

            long nowMs = capi.World.ElapsedMilliseconds;
            if (nowMs < nextHotkeyAllowedMs) return true;
            nextHotkeyAllowedMs = nowMs + HotkeyDebounceMs;

            EntityPlayer ent = capi.World.Player.Entity;
            bool hasBody = ent.WatchedAttributes.GetBool(AttrHasBody);
            bool hasGauntlets = ent.WatchedAttributes.GetBool(AttrHasGauntlets);

            if (!hasBody)
            {
                capi.ShowChatMessage("Ferrous Echo: (needs RustWalker cuirass)");
                return true;
            }

            ferrousEchoEnabled = !ferrousEchoEnabled;
            capi.ShowChatMessage($"Ferrous Echo: {(ferrousEchoEnabled ? "ON" : "OFF")}");

            if (ferrousEchoEnabled)
            {

                PerformFerrousScan(ent, showNoOreMsg: true, forceMessage: true);
            }
            else
            {
                lastFerrousKind = OreKind.None;
            }

            return true;
        }

        private bool OnHotkeyRustSight(KeyCombination comb)
        {



            if (capi?.World?.Player?.Entity == null) return true;

            bool hasHeadGear = false;
            try
            {
                var ent = capi.World.Player.Entity;
                hasHeadGear = ent.WatchedAttributes.GetBool(AttrHasHood) || ent.WatchedAttributes.GetBool(AttrHasMask);
            }
            catch { }

            if (rustSightEnabled)
            {
                rustSightEnabled = false;
                try { capi.ShowChatMessage("RustSight: OFF"); } catch { }
                return true;
            }

            if (!hasHeadGear)
            {
                rustSightEnabled = false;
                try { capi.ShowChatMessage("RustSight: requires RustWalker head gear (hood/mask)"); } catch { }
                return true;
            }


            TryInitRustVision(capi, forceReinit: false);
            if (rustVisionProgram == null || rustVisionProgram.Disposed || rustVisionRenderer == null)
            {
                rustSightEnabled = false;
                try { capi.ShowChatMessage("RustSight: shader failed to load (check client-main.log)"); } catch { }
                return true;
            }

            rustSightEnabled = true;
            try { capi.ShowChatMessage("RustSight: ON (effect scales with darkness)"); } catch { }

            return true;
        }


        private void ApplySpringHeel(Entity entity, bool enabled)
        {
            if (entity?.Stats == null) return;


            const float JumpMul = 1.75f;

            if (enabled)
            {
                TrySetOrRemoveStat(entity.Stats, "jumpHeightMul", SrcSpringHeel, JumpMul, true);


                TrySetOrRemoveStat(entity.Stats, "walkSpeedMul", SrcSpringHeel, 0f, false);
            }
            else
            {
                TrySetOrRemoveStat(entity.Stats, "jumpHeightMul", SrcSpringHeel, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "walkSpeedMul", SrcSpringHeel, 0f, false);
            }
        }


private float GetGreavesStrideBonusForTier(int tier)
        {
            float bonus;
            if (tier >= 2) bonus = clientConfig?.GreavesMoveSpeedBonusPristine ?? 0.25f;
            else if (tier == 1) bonus = clientConfig?.GreavesMoveSpeedBonusDamaged ?? 0.18f;
            else bonus = clientConfig?.GreavesMoveSpeedBonusBroken ?? 0.10f;

            if (bonus < 0f) bonus = 0f;
            if (bonus > 0.25f) bonus = 0.25f;
            return bonus;
        }

        private float GetGreavesFallMulForTier(int tier)
        {
            float mul;
            if (tier >= 2) mul = clientConfig?.GreavesFallDamageMulPristine ?? 0.00f;
            else if (tier == 1) mul = clientConfig?.GreavesFallDamageMulDamaged ?? 0.50f;
            else mul = clientConfig?.GreavesFallDamageMulBroken ?? 0.75f;

            if (mul < 0f) mul = 0f;
            if (mul > 1f) mul = 1f;
            return mul;
        }


        private const string AttrGreavesOrigFallMul = "rwm.greavesOrigFallMul";

        private void ApplyGreavesFallMultiplier(Entity entity, bool enabled, int tier)
        {
            if (entity?.Properties == null || entity?.WatchedAttributes == null) return;

            try
            {

                float orig = entity.WatchedAttributes.GetFloat(AttrGreavesOrigFallMul, float.NaN);
                if (float.IsNaN(orig))
                {
                    orig = (float)entity.Properties.FallDamageMultiplier;
                    entity.WatchedAttributes.SetFloat(AttrGreavesOrigFallMul, orig);
                }

                if (enabled)
                {
                    entity.Properties.FallDamageMultiplier = GetGreavesFallMulForTier(tier);
                }
                else
                {
                    entity.Properties.FallDamageMultiplier = orig;
                }
            }
            catch { }
        }


        private void ApplyGreavesStride(Entity entity, bool enabled, int tier)
        {
            if (entity?.Stats == null) return;

            float bonus = GetGreavesStrideBonusForTier(tier);


            if (enabled && bonus > 0f)
            {
                TrySetOrRemoveStat(entity.Stats, "walkSpeed", SrcGreavesStride, bonus, true);
                TrySetOrRemoveStat(entity.Stats, "walkspeed", SrcGreavesStride, bonus, true);
            }
            else
            {
                TrySetOrRemoveStat(entity.Stats, "walkSpeed", SrcGreavesStride, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "walkspeed", SrcGreavesStride, 0f, false);
            }


            TrySetOrRemoveStat(entity.Stats, "walkSpeedMul", SrcGreavesStride, 0f, false);


            ApplyGreavesFallMultiplier(entity, enabled, tier);
        }


        private void ApplyAuraStats(Entity entity, bool hasMask, bool hasShroud)
        {
            if (entity?.Stats == null) return;


            if (hasShroud)
            {
                TrySetOrRemoveStat(entity.Stats, "entityDetectionRangeMul", SrcShroud, 0.5f, true);
                TrySetOrRemoveStat(entity.Stats, "entityAwarenessRangeMul", SrcShroud, 0.5f, true);
                TrySetOrRemoveStat(entity.Stats, "playerVisibilityMul", SrcShroud, 0.5f, true);
            }
            else
            {
                TrySetOrRemoveStat(entity.Stats, "entityDetectionRangeMul", SrcShroud, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "entityAwarenessRangeMul", SrcShroud, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "playerVisibilityMul", SrcShroud, 0f, false);
            }


            if (hasMask)
            {
                TrySetOrRemoveStat(entity.Stats, "hostileAggroChanceMul", SrcIntimidation, 0.5f, true);
                TrySetOrRemoveStat(entity.Stats, "animalAggroChanceMul", SrcIntimidation, 0.5f, true);
                TrySetOrRemoveStat(entity.Stats, "hostileSeekingRangeMul", SrcIntimidation, 0.5f, true);
                TrySetOrRemoveStat(entity.Stats, "animalSeekingRange", SrcIntimidation, 0.01f, true);
            }
            else
            {
                TrySetOrRemoveStat(entity.Stats, "hostileAggroChanceMul", SrcIntimidation, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "animalAggroChanceMul", SrcIntimidation, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "hostileSeekingRangeMul", SrcIntimidation, 0f, false);
                TrySetOrRemoveStat(entity.Stats, "animalSeekingRange", SrcIntimidation, 0f, false);
            }
        }



        private enum OreKind
        {
            None,
            Iron,
            Copper,
            Tin,
            Meteoric
        }

        private static string OreKindToString(OreKind kind)
        {
            switch (kind)
            {
                case OreKind.Iron: return "iron";
                case OreKind.Copper: return "copper";
                case OreKind.Tin: return "tin";
                case OreKind.Meteoric: return "meteoric";
                default: return "none";
            }
        }

        private int GetWorldGameSecond()
        {


            try
            {
                if (capi?.World?.Calendar != null)
                {
                    double hrs = capi.World.Calendar.TotalHours;
                    if (hrs < 0) hrs = 0;
                    return (int)Math.Floor(hrs * 3600.0);
                }
            }
            catch { }


            if (capi?.World != null) return (int)(capi.World.ElapsedMilliseconds / 1000L);
            return 0;
        }

        private void TryFerrousEcho(EntityPlayer ent, bool hasBody)
        {
            if (capi == null || ent == null) return;

            if (!hasBody)
            {
                ferrousEchoEnabled = false;
                lastFerrousKind = OreKind.None;
                return;
            }

            if (!ferrousEchoEnabled) return;

            int nowGs = GetWorldGameSecond();
            if (nowGs < nextFerrousScanGameSecond) return;

            PerformFerrousScan(ent, showNoOreMsg: false, forceMessage: false);
        }

        private void PerformFerrousScan(EntityPlayer ent, bool showNoOreMsg, bool forceMessage)
        {
            if (capi == null || ent == null) return;

            int nowGs = GetWorldGameSecond();

            int scanInterval = clientConfig?.FerrousEchoScanIntervalGameSeconds ?? 5;
            if (scanInterval < 1) scanInterval = 1;

            int minChimeInterval = clientConfig?.FerrousEchoMinChimeIntervalGameSeconds ?? 2;
            if (minChimeInterval < 1) minChimeInterval = 1;

            int msgCooldown = clientConfig?.FerrousEchoMessageCooldownGameSeconds ?? 5;
            if (msgCooldown < 0) msgCooldown = 0;

            float vol = clientConfig?.FerrousEchoFoundVolume ?? 0.35f;
            if (vol < 0f) vol = 0f;
            if (vol > 1f) vol = 1f;

            OreKind kind = ScanForOre(ent);

            if (kind != OreKind.None)
            {
                bool allowChime = nowGs >= nextFerrousChimeGameSecond;
                if (allowChime)
                {
                    capi.World.PlaySoundAt(OrePingSound, ent, null, true, 16f, vol);
                    nextFerrousChimeGameSecond = nowGs + minChimeInterval;
                }

                bool shouldMessage = forceMessage || (kind != lastFerrousKind);
                if (shouldMessage && nowGs >= nextFerrousMsgGameSecond)
                {
                    capi.ShowChatMessage($"Ferrous Echo: {OreKindToString(kind)}");
                    nextFerrousMsgGameSecond = nowGs + msgCooldown;
                }

                lastFerrousKind = kind;
            }
            else
            {
                if (showNoOreMsg) capi.ShowChatMessage("Ferrous Echo: nothing below");
                lastFerrousKind = OreKind.None;
            }

            nextFerrousScanGameSecond = nowGs + scanInterval;
        }

        private OreKind ScanForOre(EntityPlayer ent)
        {

            bool hasBody = ent.WatchedAttributes.GetBool(AttrHasBody);
            bool hasGauntlets = ent.WatchedAttributes.GetBool(AttrHasGauntlets);
            if (!hasBody) return OreKind.None;


            bool fullSet = hasBody && ent.WatchedAttributes.GetBool(AttrHasHood) && ent.WatchedAttributes.GetBool(AttrHasLegs);

            int maxDepth = fullSet ? 25 : 10;
            int radius = fullSet ? 2 : 1;

            BlockPos basePos = ent.Pos.AsBlockPos;
            int startY = basePos.Y - 1;
            int minY = Math.Max(1, startY - maxDepth);

            IBlockAccessor ba = capi.World.BlockAccessor;
            BlockPos tmpPos = new BlockPos();

            for (int y = startY; y >= minY; y--)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dz = -radius; dz <= radius; dz++)
                    {
                        tmpPos.Set(basePos.X + dx, y, basePos.Z + dz);
                        Block b = ba.GetBlock(tmpPos);
                        if (b == null) continue;

                        OreKind kind = ClassifyOreBlock(b);
                        if (kind != OreKind.None) return kind;
                    }
                }
            }

            return OreKind.None;
        }

        private static OreKind ClassifyOreBlock(Block b)
        {
            if (b?.Code == null) return OreKind.None;

            string path = (b.Code.Path ?? string.Empty).ToLowerInvariant();


            if (path.Contains("meteor") || path.Contains("meteoric") || path.Contains("meteorite"))
            {
                return OreKind.Meteoric;
            }


            if (path.Contains("nativecopper")) return OreKind.Copper;


            if (path.Contains("cassiterite")) return OreKind.Tin;


            if (path.Contains("hematite") || path.Contains("magnetite") || path.Contains("limonite")) return OreKind.Iron;


            if (path.Contains("ore"))
            {
                if (path.Contains("copper")) return OreKind.Copper;
                if (path.Contains("tin")) return OreKind.Tin;
                if (path.Contains("iron")) return OreKind.Iron;
            }

            return OreKind.None;
        }



        private void ApplyRustSight(bool enabled)
        {
            if (capi?.Render == null) return;

            object uniforms = capi.Render.ShaderUniforms;
            if (uniforms == null) return;

            CacheUniforms(uniforms.GetType());


            if (enabled && !HasAnyVisualUniforms())
            {
                if (!rustSightUniformWarned)
                {
                    capi.ShowChatMessage("RustSight: shader uniforms not found on this VS build (post-process hook missing)");
                    rustSightUniformWarned = true;
                }
                return;
            }

            if (!uniformsBaselineCaptured)
            {
                CaptureUniformBaseline(uniforms);
                uniformsBaselineCaptured = true;
            }


            if (enabled)
            {
                ApplyRustSightEnabled(uniforms);
            }
            else
            {
                RestoreUniformBaseline(uniforms);
            }
        }

        private bool HasAnyVisualUniforms()
        {

            return HasUniform("ExtraGamma") ||
                   HasUniform("BrightnessLevel") ||
                   HasUniform("ContrastLevel") ||
                   HasUniform("SepiaLevel") ||
                   HasUniform("GlitchEffectStrength") ||
                   HasUniform("MinLight") ||
                   HasUniform("MaxSat");
        }

        private bool HasUniform(string name)
        {
            return uniformFields.ContainsKey(name) || uniformProps.ContainsKey(name);
        }

        private void CacheUniforms(Type uniformsType)
        {
            if (uniformsCached || uniformsType == null) return;


            CacheUniform(uniformsType, "ExtraGamma");
            CacheUniform(uniformsType, "GammaLevel");
            CacheUniform(uniformsType, "BrightnessLevel");
            CacheUniform(uniformsType, "ContrastLevel");
            CacheUniform(uniformsType, "SepiaLevel");
            CacheUniform(uniformsType, "GlitchEffectStrength");

            CacheUniform(uniformsType, "MinLight");
            CacheUniform(uniformsType, "MaxLight");
            CacheUniform(uniformsType, "MinSat");
            CacheUniform(uniformsType, "MaxSat");


            CacheUniform(uniformsType, "NightVisionStrength");
            CacheUniform(uniformsType, "ExtraSepia");
            CacheUniform(uniformsType, "ExtraContrastLevel");
            CacheUniform(uniformsType, "ExtraContrast");

            uniformsCached = true;
        }

        private void CacheUniform(Type uniformsType, string name)
        {
            FieldInfo fi = FindFloatField(uniformsType, name);
            if (fi != null) uniformFields[name] = fi;

            PropertyInfo pi = FindFloatProperty(uniformsType, name);
            if (pi != null) uniformProps[name] = pi;
        }

        private void CaptureUniformBaseline(object uniforms)
        {
            baselineUniforms.Clear();

            CaptureBaseline(uniforms, "ExtraGamma");
            CaptureBaseline(uniforms, "GammaLevel");
            CaptureBaseline(uniforms, "BrightnessLevel");
            CaptureBaseline(uniforms, "ContrastLevel");
            CaptureBaseline(uniforms, "SepiaLevel");
            CaptureBaseline(uniforms, "GlitchEffectStrength");

            CaptureBaseline(uniforms, "MinLight");
            CaptureBaseline(uniforms, "MaxLight");
            CaptureBaseline(uniforms, "MinSat");
            CaptureBaseline(uniforms, "MaxSat");


            CaptureBaseline(uniforms, "NightVisionStrength");
            CaptureBaseline(uniforms, "ExtraSepia");
            CaptureBaseline(uniforms, "ExtraContrastLevel");
            CaptureBaseline(uniforms, "ExtraContrast");
        }

        private void CaptureBaseline(object uniforms, string name)
        {
            FieldInfo fi;
            PropertyInfo pi;
            uniformFields.TryGetValue(name, out fi);
            uniformProps.TryGetValue(name, out pi);

            float v = GetUniformFloat(uniforms, fi, pi);
            baselineUniforms[name] = v;
        }

        private void RestoreUniformBaseline(object uniforms)
        {
            foreach (var kvp in baselineUniforms)
            {
                FieldInfo fi;
                PropertyInfo pi;
                uniformFields.TryGetValue(kvp.Key, out fi);
                uniformProps.TryGetValue(kvp.Key, out pi);

                SetUniformFloat(uniforms, fi, pi, kvp.Value);
            }
        }

        private float GetBaseline(string name, float fallback)
        {
            float v;
            if (baselineUniforms.TryGetValue(name, out v)) return v;
            return fallback;
        }

        private void ApplyRustSightEnabled(object uniforms)
        {

            float baseExtraGamma = GetBaseline("ExtraGamma", 1f);
            float baseGammaLevel = GetBaseline("GammaLevel", 1f);
            float baseBrightness = GetBaseline("BrightnessLevel", 1f);
            float baseContrast = GetBaseline("ContrastLevel", 0f);
            float baseSepia = GetBaseline("SepiaLevel", 0f);
            float baseGlitch = GetBaseline("GlitchEffectStrength", 0f);

            float baseMinLight = GetBaseline("MinLight", 0f);
            float baseMaxLight = GetBaseline("MaxLight", 1f);
            float baseMinSat = GetBaseline("MinSat", 0f);
            float baseMaxSat = GetBaseline("MaxSat", 1f);


            float extraGammaMul = clientConfig?.RustSightExtraGammaMul ?? 1.60f;
            float brightnessMul = clientConfig?.RustSightBrightnessMul ?? 1.12f;

            float sepiaAdd = clientConfig?.RustSightSepiaAdd ?? 0.45f;
            float contrastAdd = clientConfig?.RustSightContrastAdd ?? 0.10f;
            float glitchAdd = clientConfig?.RustSightGlitchAdd ?? 0.12f;

            float minLightAdd = clientConfig?.RustSightMinLightAdd ?? 0.06f;
            float maxSatMul = clientConfig?.RustSightMaxSatMul ?? 0.85f;

            float gammaLevelMul = clientConfig?.RustSightGammaLevelMul ?? 1.0f;
            float maxLightAdd = clientConfig?.RustSightMaxLightAdd ?? 0.0f;
            float minSatAdd = clientConfig?.RustSightMinSatAdd ?? 0.0f;


            SetUniformIfExists(uniforms, "ExtraGamma", Clamp(baseExtraGamma * extraGammaMul, 0.05f, 10f));
            SetUniformIfExists(uniforms, "GammaLevel", Clamp(baseGammaLevel * gammaLevelMul, 0.05f, 10f));

            SetUniformIfExists(uniforms, "BrightnessLevel", Clamp(baseBrightness * brightnessMul, 0.01f, 10f));
            SetUniformIfExists(uniforms, "ContrastLevel", Clamp(baseContrast + contrastAdd, -1f, 2f));
            SetUniformIfExists(uniforms, "SepiaLevel", Clamp01(baseSepia + sepiaAdd));

            SetUniformIfExists(uniforms, "GlitchEffectStrength", Clamp01(baseGlitch + glitchAdd));

            SetUniformIfExists(uniforms, "MinLight", Clamp01(baseMinLight + minLightAdd));
            SetUniformIfExists(uniforms, "MaxLight", Clamp01(baseMaxLight + maxLightAdd));

            SetUniformIfExists(uniforms, "MinSat", Clamp01(baseMinSat + minSatAdd));
            SetUniformIfExists(uniforms, "MaxSat", Clamp01(baseMaxSat * maxSatMul));



            float baseExtraSepia = GetBaseline("ExtraSepia", 0f);
            float baseExtraContrastLevel = GetBaseline("ExtraContrastLevel", 0f);
            float baseExtraContrast = GetBaseline("ExtraContrast", 0f);

            SetUniformIfExists(uniforms, "ExtraSepia", Clamp01(baseExtraSepia + sepiaAdd));
            SetUniformIfExists(uniforms, "ExtraContrastLevel", Clamp(baseExtraContrastLevel + contrastAdd, -1f, 2f));
            SetUniformIfExists(uniforms, "ExtraContrast", Clamp(baseExtraContrast + contrastAdd, -1f, 2f));
        }

        private void SetUniformIfExists(object uniforms, string name, float value)
        {
            FieldInfo fi;
            PropertyInfo pi;
            uniformFields.TryGetValue(name, out fi);
            uniformProps.TryGetValue(name, out pi);

            if (fi == null && pi == null) return;

            SetUniformFloat(uniforms, fi, pi, value);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);



        private struct GearState
        {
            public bool HasHood;
            public bool HasBody;
            public bool HasLegs;
            public bool HasBoots;
            public bool HasGauntlets;
            public bool HasMask;
            public bool HasScarf;
            public bool HasScarfReinf;
        }

        private GearState ComputeGearState(IServerPlayer player)
        {
            GearState state = new GearState();

            IInventory inv = player.InventoryManager.GetOwnInventory("character");
            if (inv == null) return state;

            foreach (ItemSlot slot in inv)
            {
                if (slot?.Itemstack?.Collectible?.Code == null) continue;

                AssetLocation code = slot.Itemstack.Collectible.Code;
                string domain = code.Domain ?? "";
                string path = code.Path ?? "";




                if (!domain.Equals("rustwalkermail", StringComparison.OrdinalIgnoreCase) &&
                    !path.Contains("rustwalker", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string p = path.ToLowerInvariant();

                if (p.Contains("hood") || p.Contains("cowl")) state.HasHood = true;

                if (p.Contains("cuirass") || p.Contains("armor-body") || p.Contains("body") || p.Contains("chest")) state.HasBody = true;

                if (p.Contains("greaves") || p.Contains("armor-legs") || p.Contains("legs") || p.Contains("leg")) state.HasLegs = true;

                if (p.Contains("boots") || p.Contains("boot") || p.Contains("feet") || p.Contains("foot")) state.HasBoots = true;


                if (p.Contains("gauntlet") || p.Contains("gauntlets") || p.Contains("glove") || p.Contains("gloves")) state.HasGauntlets = true;

                if (p.Contains("mask")) state.HasMask = true;

                if (p.Contains("scarf"))
                {
                    state.HasScarf = true;
                    if (p.Contains("reinforced") || p.Contains("armor") || p.Contains("scarfarmor")) state.HasScarfReinf = true;
                }
            }

            return state;
        }


        private void TryDiscourageNearbyHostiles(EntityPlayer player, bool hasMask, bool hasShroud)
        {
            if (sapi == null || player == null) return;
            if (!hasMask && !hasShroud) return;

            try
            {

                MethodInfo mi = sapi.World.GetType().GetMethod("GetEntitiesAround", new Type[] { typeof(Vec3d), typeof(float), typeof(float) });
                if (mi == null) return;

                object res = mi.Invoke(sapi.World, new object[] { player.Pos.XYZ, 26f, 10f });
                Array arr = res as Array;
                if (arr == null) return;


                float shroudChance = hasShroud ? 0.5f : 0f;

                foreach (object o in arr)
                {
                    Entity e = o as Entity;
                    if (e == null || e.EntityId == player.EntityId) continue;

                    EntityAgent agent = e as EntityAgent;
                    if (agent == null) continue;


                    if (hasMask && IsPredatorEntity(agent))
                    {
                        if (!IsPacifyProvoked(agent, player))
                        {
                            TryClearTarget(agent, player);
                        }
                        continue;
                    }


                    if (hasShroud)
                    {
                        if (rng.NextDouble() > shroudChance) continue;
                        TryClearTarget(agent, player);
                    }
                }
            }
            catch
            {
            }
        }

        private bool IsPacifyProvoked(EntityAgent agent, EntityPlayer player)
        {
            if (sapi == null || agent == null || player == null) return false;

            long until = 0;
            try { until = agent.WatchedAttributes.GetLong(AttrMaskProvokedUntilMs, 0); } catch { until = 0; }
            if (until <= sapi.World.ElapsedMilliseconds) return false;

            long byId = 0;
            try { byId = agent.WatchedAttributes.GetLong(AttrMaskProvokedById, 0); } catch { byId = 0; }

            return byId == player.EntityId;
        }

        private static bool IsPredatorEntity(EntityAgent agent)
        {
            try
            {
                string path = agent?.Code?.Path?.ToLowerInvariant() ?? "";
                if (path.Length == 0) return false;


                if (path.Contains("bear")) return true;
                if (path.Contains("wolf")) return true;
                if (path.Contains("hyena")) return true;
                if (path.Contains("lion")) return true;
                if (path.Contains("tiger")) return true;
                if (path.Contains("cougar") || path.Contains("panther")) return true;
                if (path.Contains("sabre") || path.Contains("sabertooth")) return true;

                return false;
            }
            catch { return false; }
        }

        private static void TryClearTarget(EntityAgent agent, EntityPlayer player)
        {
            if (agent == null || player == null) return;

            try
            {
                Type t = agent.GetType();


                foreach (PropertyInfo pi in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!pi.CanRead || !pi.CanWrite) continue;
                    if (!typeof(Entity).IsAssignableFrom(pi.PropertyType)) continue;

                    string n = (pi.Name ?? "").ToLowerInvariant();
                    if (!(n.Contains("attacktarget") || n.Contains("targetentity") || n == "target" || n.Contains("entitytarget"))) continue;

                    Entity cur = pi.GetValue(agent) as Entity;
                    if (cur != null && cur.EntityId == player.EntityId)
                    {
                        pi.SetValue(agent, null);
                        return;
                    }
                }


                foreach (FieldInfo fi in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!typeof(Entity).IsAssignableFrom(fi.FieldType)) continue;

                    string n = (fi.Name ?? "").ToLowerInvariant();
                    if (!(n.Contains("attacktarget") || n.Contains("targetentity") || n == "target" || n.Contains("entitytarget"))) continue;

                    Entity cur = fi.GetValue(agent) as Entity;
                    if (cur != null && cur.EntityId == player.EntityId)
                    {
                        fi.SetValue(agent, null);
                        return;
                    }
                }
            }
            catch
            {

            }



            try { TryClearTaskAiTargets(agent, player); } catch { }

        }


        private static void TryClearTaskAiTargets(EntityAgent agent, EntityPlayer player)
        {
            if (agent == null || player == null) return;
            long pid = player.EntityId;

            try
            {
                Type at = agent.GetType();

                foreach (FieldInfo fi in at.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    object v = null;
                    try { v = fi.GetValue(agent); } catch { }
                    if (v == null) continue;

                    if (IsTaskAiLikeType(v.GetType()))
                    {
                        if (ClearTargetsRecursive(v, pid, 4)) return;
                        continue;
                    }

                    if (v is System.Collections.IEnumerable en && !(v is string))
                    {
                        foreach (object item in en)
                        {
                            if (item == null) continue;
                            if (!IsTaskAiLikeType(item.GetType())) continue;
                            if (ClearTargetsRecursive(item, pid, 4)) return;
                        }
                    }
                }

                foreach (PropertyInfo pi in at.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!pi.CanRead) continue;

                    object v = null;
                    try { v = pi.GetValue(agent, null); } catch { }
                    if (v == null) continue;

                    if (IsTaskAiLikeType(v.GetType()))
                    {
                        if (ClearTargetsRecursive(v, pid, 4)) return;
                        continue;
                    }

                    if (v is System.Collections.IEnumerable en && !(v is string))
                    {
                        foreach (object item in en)
                        {
                            if (item == null) continue;
                            if (!IsTaskAiLikeType(item.GetType())) continue;
                            if (ClearTargetsRecursive(item, pid, 4)) return;
                        }
                    }
                }
            }
            catch { }
        }

        private static bool IsTaskAiLikeType(Type t)
        {
            try
            {
                string n = (t.FullName ?? t.Name ?? "").ToLowerInvariant();
                if (n.Contains("taskai")) return true;
                if (n.Contains("aitask")) return true;
                if (n.Contains("entitybehaviortask")) return true;
                return false;
            }
            catch { return false; }
        }

        private static bool ClearTargetsRecursive(object obj, long targetEntityId, int depth)
        {
            if (obj == null || depth <= 0) return false;

            try
            {
                if (obj is System.Collections.IEnumerable en && !(obj is string))
                {
                    foreach (object item in en)
                    {
                        if (item == null) continue;
                        if (ClearTargetsRecursive(item, targetEntityId, depth - 1)) return true;
                    }
                }

                Type t = obj.GetType();

                foreach (FieldInfo fi in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    Type ft = fi.FieldType;

                    if (typeof(Entity).IsAssignableFrom(ft))
                    {
                        Entity cur = null;
                        try { cur = fi.GetValue(obj) as Entity; } catch { cur = null; }

                        if (cur != null && cur.EntityId == targetEntityId)
                        {
                            try { fi.SetValue(obj, null); } catch { }
                            return true;
                        }
                        continue;
                    }

                    if (ft == typeof(string) || ft.IsPrimitive) continue;

                    object child = null;
                    try { child = fi.GetValue(obj); } catch { child = null; }
                    if (child == null) continue;

                    if (IsTaskAiLikeType(child.GetType()) || (child is System.Collections.IEnumerable && !(child is string)))
                    {
                        if (ClearTargetsRecursive(child, targetEntityId, depth - 1)) return true;
                    }
                }

                foreach (PropertyInfo pi in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (!pi.CanRead) continue;

                    Type pt = pi.PropertyType;

                    if (typeof(Entity).IsAssignableFrom(pt))
                    {
                        Entity cur = null;
                        try { cur = pi.GetValue(obj, null) as Entity; } catch { cur = null; }

                        if (cur != null && cur.EntityId == targetEntityId && pi.CanWrite)
                        {
                            try { pi.SetValue(obj, null, null); } catch { }
                            return true;
                        }
                        continue;
                    }

                    if (pt == typeof(string) || pt.IsPrimitive) continue;

                    object child = null;
                    try { child = pi.GetValue(obj, null); } catch { child = null; }
                    if (child == null) continue;

                    if (IsTaskAiLikeType(child.GetType()) || (child is System.Collections.IEnumerable && !(child is string)))
                    {
                        if (ClearTargetsRecursive(child, targetEntityId, depth - 1)) return true;
                    }
                }
            }
            catch { }

            return false;
        }


        private static void SetWatchedBool(Entity entity, string key, bool value)
        {
            if (entity?.WatchedAttributes == null) return;

            bool old = entity.WatchedAttributes.GetBool(key);
            if (old == value) return;

            entity.WatchedAttributes.SetBool(key, value);
            entity.WatchedAttributes.MarkPathDirty(key);
        }

        private static void SetWatchedInt(Entity entity, string key, int value)
        {
            if (entity?.WatchedAttributes == null) return;

            int old = 0;
            try { old = entity.WatchedAttributes.GetInt(key); } catch { old = 0; }
            if (old == value) return;

            entity.WatchedAttributes.SetInt(key, value);
            entity.WatchedAttributes.MarkPathDirty(key);
        }



        private static FieldInfo FindFloatField(Type t, string name)
        {
            FieldInfo fi = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fi == null) return null;

            if (fi.FieldType == typeof(float) || fi.FieldType == typeof(double)) return fi;
            return null;
        }

        private static PropertyInfo FindFloatProperty(Type t, string name)
        {
            PropertyInfo pi = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (pi == null) return null;

            if (pi.PropertyType == typeof(float) || pi.PropertyType == typeof(double)) return pi;
            return null;
        }

        private static FieldInfo FindEntityField(Type t, string name)
        {
            FieldInfo fi = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fi == null) return null;

            if (typeof(Entity).IsAssignableFrom(fi.FieldType)) return fi;
            return null;
        }

        private static PropertyInfo FindEntityProperty(Type t, string name)
        {
            PropertyInfo pi = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (pi == null) return null;

            if (typeof(Entity).IsAssignableFrom(pi.PropertyType)) return pi;
            return null;
        }

        private static float GetUniformFloat(object uniforms, FieldInfo field, PropertyInfo prop)
        {
            if (uniforms == null) return 0f;

            try
            {
                if (field != null)
                {
                    object val = field.GetValue(uniforms);
                    if (val is float f) return f;
                    if (val is double d) return (float)d;
                }

                if (prop != null && prop.CanRead)
                {
                    object val = prop.GetValue(uniforms, null);
                    if (val is float f) return f;
                    if (val is double d) return (float)d;
                }
            }
            catch { }

            return 0f;
        }

        private static void SetUniformFloat(object uniforms, FieldInfo field, PropertyInfo prop, float value)
        {
            if (uniforms == null) return;

            try
            {
                if (field != null)
                {
                    if (field.FieldType == typeof(float)) field.SetValue(uniforms, value);
                    else if (field.FieldType == typeof(double)) field.SetValue(uniforms, (double)value);
                    return;
                }

                if (prop != null && prop.CanWrite)
                {
                    if (prop.PropertyType == typeof(float)) prop.SetValue(uniforms, value, null);
                    else if (prop.PropertyType == typeof(double)) prop.SetValue(uniforms, (double)value, null);
                    return;
                }
            }
            catch { }
        }



        private static bool statsMethodsCached;
        private static MethodInfo statsSet_4_ssfb;
        private static MethodInfo statsSet_3_ssf;
        private static MethodInfo statsSet_3_sfb;
        private static MethodInfo statsSet_2_sf;
        private static MethodInfo statsRemove_2_ss;
        private static MethodInfo statsRemove_1_s;

        private static void CacheStatsMethods(EntityStats stats)
        {
            if (statsMethodsCached || stats == null) return;

            Type t = stats.GetType();
            MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public);

            foreach (MethodInfo m in methods)
            {
                if (m.Name == "Set")
                {
                    ParameterInfo[] p = m.GetParameters();

                    if (p.Length == 4 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(string) && p[2].ParameterType == typeof(float) && p[3].ParameterType == typeof(bool))
                        statsSet_4_ssfb = m;

                    if (p.Length == 3 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(string) && p[2].ParameterType == typeof(float))
                        statsSet_3_ssf = m;

                    if (p.Length == 3 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(float) && p[2].ParameterType == typeof(bool))
                        statsSet_3_sfb = m;

                    if (p.Length == 2 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(float))
                        statsSet_2_sf = m;
                }

                if (m.Name == "Remove")
                {
                    ParameterInfo[] p = m.GetParameters();

                    if (p.Length == 2 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(string))
                        statsRemove_2_ss = m;

                    if (p.Length == 1 && p[0].ParameterType == typeof(string))
                        statsRemove_1_s = m;
                }
            }

            statsMethodsCached = true;
        }




        private static void TrySetOrRemoveStat(EntityStats stats, string statName, string source, float value, bool enabled)
        {
            if (stats == null || string.IsNullOrEmpty(statName)) return;

            CacheStatsMethods(stats);

            try
            {
                if (enabled)
                {
                    if (statsSet_4_ssfb != null)
                        statsSet_4_ssfb.Invoke(stats, new object[] { statName, source, value, true });
                    else if (statsSet_3_ssf != null)
                        statsSet_3_ssf.Invoke(stats, new object[] { statName, source, value });
                    else if (statsSet_3_sfb != null)
                        statsSet_3_sfb.Invoke(stats, new object[] { statName, value, true });
                    else if (statsSet_2_sf != null)
                        statsSet_2_sf.Invoke(stats, new object[] { statName, value });
                }
                else
                {
                    if (statsRemove_2_ss != null)
                        statsRemove_2_ss.Invoke(stats, new object[] { statName, source });
                    else if (statsRemove_1_s != null)
                        statsRemove_1_s.Invoke(stats, new object[] { statName });
                }
            }
            catch
            {

            }
        }

        public override void Dispose()
        {

            try { rustSightEnabled = false; } catch { }

            try
            {
                if (capi != null)
                {
                    try { DisposeRustVision(capi); } catch { }
                }
            }
            catch { }

            base.Dispose();
        }
    }
}
