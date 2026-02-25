using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Borkinator.MobileController;
using TMPro;

[RequireComponent(typeof(MobileClient))]
public class MobileControllerUI : MonoBehaviour
{
    public MobileClient client;
    public FloatingJoystick leftJoystick;

    [Header("Buttons UI")]
    public PlayerInput playerInput;
    public GameObject buttonView;

    [Header("Server List UI")]
    public RectTransform contentParent;
    public GameObject serverEntryPrefab;
    public GameObject scrollView;

    private readonly Dictionary<string, GameObject> serverEntries = new();

    private void Awake()
    {
        client.OnServerDiscovered += AddServerEntry;
        client.OnConnected += ShowButtons;
        client.OnDisconnected += HideButtons;
        client.OnDisconnected += ShowServerlist;

        HideButtons();

        // Bind buttons
        var inputActions = playerInput.currentActionMap;
        inputActions["A"].performed += ctx => client.ButtonA = true;
        inputActions["A"].canceled += ctx => client.ButtonA = false;
        inputActions["B"].performed += ctx => client.ButtonB = true;
        inputActions["B"].canceled += ctx => client.ButtonB = false;
        inputActions["X"].performed += ctx => client.ButtonX = true;
        inputActions["X"].canceled += ctx => client.ButtonX = false;
        inputActions["Y"].performed += ctx => client.ButtonY = true;
        inputActions["Y"].canceled += ctx => client.ButtonY = false;
    }

    private void Update()
    {
        client.LeftX = leftJoystick.Horizontal;
        client.LeftY = leftJoystick.Vertical;
    }

    private void AddServerEntry(string title, string ip, int tcpPort, int udpPort)
    {
        if (serverEntries.ContainsKey(ip)) return;

        var entryGO = Instantiate(serverEntryPrefab, contentParent);
        var text = entryGO.GetComponentInChildren<TMP_Text>();
        var button = entryGO.GetComponentInChildren<Button>();

        text.text = $"{title} ({ip})";

        button.onClick.AddListener(() =>
        {
            client.SetServer(ip, tcpPort, udpPort);
            scrollView.SetActive(false);
        });

        serverEntries[ip] = entryGO;
    }

    private void ShowButtons()
    {
        buttonView.SetActive(true);
    }

    private void HideButtons()
    {
        buttonView.SetActive(false);
    }

    private void ShowServerlist()
    {
        scrollView.SetActive(true);
        for (int i = 0; i < contentParent.childCount; i++)
        {
            var child = contentParent.GetChild(i).gameObject;
            Destroy(child);
        }
        serverEntries.Clear();
    }
}