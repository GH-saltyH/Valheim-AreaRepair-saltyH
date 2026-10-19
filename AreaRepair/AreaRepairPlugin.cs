using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using System;
using System.Collections.Generic;

namespace AreaRepair
{
    public enum RepairTargetFilter
    {
        OwnOnly,
        IncludeOtherPlayers,
        AllRepairablePieces
    }

    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class AreaRepairPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.saltyh.AreaRepair";
        public const string PluginName = "Area Repair";
        public const string PluginVersion = "1.0.0";

        private ConfigEntry<bool> _enabled;
        private ConfigEntry<KeyboardShortcut> _hotkey;
        private ConfigEntry<float> _radius;
        private ConfigEntry<RepairTargetFilter> _filter;
        private ConfigEntry<bool> _showNotification;

        private void Awake()
        {
            _enabled = Config.Bind("General", "Enabled", true,
                "Enable or disable camera-centered area repair.");
            _hotkey = Config.Bind("Hotkey", "Repair Hotkey", new KeyboardShortcut(KeyCode.F7),
                "Press once to repair damaged structures within the camera radius.");
            _radius = Config.Bind("Repair", "Radius", 20f,
                new ConfigDescription("Repair radius in meters from the active camera.",
                    new AcceptableValueRange<float>(1f, 100f)));
            _filter = Config.Bind("Repair", "Target Filter", RepairTargetFilter.AllRepairablePieces,
                "OwnOnly: your pieces only. IncludeOtherPlayers: all player-built pieces. " +
                "AllRepairablePieces: any damaged structure with Piece and WearNTear, including world-generated ruins.");
            _showNotification = Config.Bind("General", "Show Notification", true,
                "Show the number of repair requests sent.");

            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded.");
        }

        private void Update()
        {
            if (!_enabled.Value || !_hotkey.Value.IsDown())
                return;

            Player player = Player.m_localPlayer;
            if (player == null || ZNetScene.instance == null)
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            try
            {
                int requested = RepairNearCamera(player, camera.transform.position);
                if (_showNotification.Value)
                {
                    player.Message(MessageHud.MessageType.Center,
                        "Area repair: " + requested + " repair request(s)");
                }
            }
            catch (Exception exception)
            {
                Logger.LogError("Area repair failed: " + exception);
            }
        }

        private int RepairNearCamera(Player player, Vector3 center)
        {
            List<WearNTear> instances = WearNTear.GetAllInstances();
            if (instances == null)
                return 0;

            float radius = _radius.Value;
            float radiusSquared = radius * radius;
            RepairTargetFilter filter = _filter.Value;
            bool playerBuiltOnly = filter != RepairTargetFilter.AllRepairablePieces;
            bool ownOnly = filter == RepairTargetFilter.OwnOnly;
            long playerId = ownOnly ? player.GetPlayerID() : 0L;
            int requests = 0;

            // Traverse the game's existing, loaded WearNTear registry.
            // No Physics overlaps, GetComponentsInChildren, or scene-wide FindObjects calls.
            for (int i = 0; i < instances.Count; ++i)
            {
                WearNTear wear = instances[i];
                if (wear == null || !wear.gameObject.activeInHierarchy)
                    continue;

                Vector3 delta = wear.transform.position - center;
                if (delta.sqrMagnitude > radiusSquared)
                    continue;

                // A full-health piece cannot be repaired; avoid component lookups and RPC.
                if (wear.GetHealthPercentage() >= 0.9999f)
                    continue;

                Piece piece = wear.GetComponent<Piece>();
                if (piece == null)
                    continue;

                // Only restrict creator metadata for player-built filter modes.
                // World-generated repairable pieces can have no player creator.
                if (playerBuiltOnly && !piece.IsPlacedByPlayer())
                    continue;

                if (ownOnly && piece.GetCreator() != playerId)
                    continue;

                ZNetView networkView = wear.GetComponent<ZNetView>();
                if (networkView == null || !networkView.IsValid())
                    continue;

                // Vanilla repair routes its own RPC to the ZDO owner.
                // Do not modify the ZDO health value or claim network ownership here.
                if (wear.Repair())
                    ++requests;
            }

            return requests;
        }
    }
}
