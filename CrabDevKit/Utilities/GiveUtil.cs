using BepInEx.IL2CPP.Utils;
using CrabDevKit.Intermediary;
using System;
using System.Collections;
using UnityEngine;

namespace CrabDevKit.Utilities;

public static class GiveUtil
{
    private const int PickupDelaySlackMilliseconds = 50;
    private const float MillisecondsPerSecond = 1000f;
    private const float MaximumPickupDelaySeconds = 1f;


    public static void GiveItem(ulong clientId, int itemId, int ammo = -1)
    {
        if (!GameManager.Instance.activePlayers.ContainsKey(clientId) || GameManager.Instance.activePlayers[clientId].dead || !ItemManager.idToItem.ContainsKey(itemId))
            return;

        ItemData item = ItemManager.idToItem[itemId];

        if (item.type == ItemData_ItemType.Other || item.type == ItemData_ItemType.Ammo)
        {
            ServerSend.DropItem(clientId, itemId, SharedObjectManager.Instance.GetNextId(), ammo < 0 ? item.maxAmmo : ammo);
            return;
        }

        if (item.type == ItemData_ItemType.Melee || item.type == ItemData_ItemType.Throwable || ammo < 0 || ammo == item.maxAmmo)
        {
            GameServer.ForceGiveWeapon(clientId, itemId, SharedObjectManager.Instance.GetNextId());
            return;
        }

        GameServer.Instance.StartCoroutine(GiveItemCoroutine(clientId, itemId, ammo < 0 ? item.maxAmmo : ammo));
    }

    private static IEnumerator GiveItemCoroutine(ulong clientId, int itemId, int ammo)
    {
        int uniqueObjectId = SharedObjectManager.Instance.GetNextId();
        ServerSend.DropItem(clientId, itemId, uniqueObjectId, ammo);

        yield return new WaitForSeconds(Mathf.Min((LobbyManager.Instance.get_clients()[LobbyManager.steamIdToUID[clientId]].get_ping() + PickupDelaySlackMilliseconds) / MillisecondsPerSecond, MaximumPickupDelaySeconds));
        if (!GameManager.Instance.activePlayers.ContainsKey(clientId) || GameManager.Instance.activePlayers[clientId].dead || !LobbyManager.steamIdToUID.ContainsKey(clientId) || !SharedObjectManager.Instance.get_sharedObjects().ContainsKey(uniqueObjectId))
            yield break;

        Packet packet = new();
        packet.SetBytes(BitConverter.GetBytes(uniqueObjectId));

        ServerHandle.TryInteract(clientId, packet);

        packet.Dispose();
    }
}