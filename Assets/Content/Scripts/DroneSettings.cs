using UnityEngine;

public enum InputMode { Keyboard, Gamepad }

public class DroneSettings : MonoBehaviour
{
    public InputMode inputMode = InputMode.Keyboard;
}