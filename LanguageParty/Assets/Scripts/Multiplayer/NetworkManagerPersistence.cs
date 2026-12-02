/*
NetworkManagerPersistence.cs
Keeps the network object alive when scenes change so the connection doesn't drop.
*/
using UnityEngine;

public class NetworkManagerPersistence : MonoBehaviour {
    private void Awake() {
        DontDestroyOnLoad(gameObject);
    }
}