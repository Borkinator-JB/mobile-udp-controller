# Borkinator UDP Controller – Mobile Client  

A Unity project that turns a phone (or any Unity build) into a TCP/UDP controller.

Designed to work with the UDP Controller Server. which works with Unity's input system:
https://github.com/borkinator-jb/udp-controller-module

---

## About

- Discovers running servers via UDP broadcast
- Displays all available games in a scrollable list
- Connects via TCP (session handshake)
- Streams real-time input via UDP (33-byte fixed packet)

---

## Networking Model

### Discovery (UDP Broadcast)

The client listens for broadcast packets containing:

| Field | Size |
|-------|------|
| "BMCT" magic | 4 bytes |
| TCP port | 2 bytes |
| UDP port | 2 bytes |
| Maximum connections | 1 byte |
| Current connections | 1 byte |
| Title length | 1 byte |
| Title (UTF8) | variable |

Each broadcast appears as a selectable entry in the UI.

---

### TCP Handshake

When connecting:

- Client connects to server TCP port
- Server sends 16-byte session GUID
- GUID is required for all UDP packets

---

### UDP Input Packet (33 bytes)

Sent at fixed interval (default 20Hz):

| Offset | Size | Description |
|--------|------|------------|
| 0 | 16 | Session GUID |
| 16 | 1 | Button bitmask |
| 17 | 4 | Left Stick X (float) |
| 21 | 4 | Left Stick Y (float) |
| 25 | 4 | Right Stick X (float) |
| 29 | 4 | Right Stick Y (float) |

#### Button Bitmask

| Bit | Button |
|-----|--------|
| 0 | A |
| 1 | B |
| 2 | X |
| 3 | Y |

---

## Requirements

- Unity 6000.3
- Input System (`com.unity.inputsystem`)
- Server running on the same LAN

---

## Usage

1. Open project in Unity 6000.3  
2. Build to Android / iOS (or run in Editor)  
3. Start the UDP Controller Server  
4. Launch app  
5. Select discovered server  
6. Controller UI activates and begins streaming input  

---

## Use Cases

- Phone-as-controller setups
- LAN multiplayer prototypes
- Game jam networking
- Interactive installations

---

## Attributions

UI Element buttons from Mikkel Julian "Arks" Petersen

- https://arks.itch.io
- https://arks.itch.io/xbox-buttons