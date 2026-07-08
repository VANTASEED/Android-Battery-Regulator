# Android Battery Regulator

Android Battery Regulator is a desktop application developed by VANTASEED that automatically manages and regulates the battery charging cycle of connected Android devices via ADB.

GitHub Profile: [VANTASEED](https://github.com/VANTASEED)

---

## Why This Software is Needed

Android devices that are constantly connected to a PC or power source—such as testing devices, dedicated wall dashboards, or USB tethering modems—often suffer from battery degradation, overheating, and eventual battery swelling. 

Because standard Android systems continue to trickle-charge the battery at 100%, keeping them plugged in indefinitely reduces their lifespan. This software prevents continuous charging by programmatically stopping the charge cycle at a user-defined threshold and resuming it only when the battery drops to a safe level.

---

## How It Works

The application communicates with your Android device using the Android Debug Bridge (ADB):

1. **Detection**: It checks for ADB on your system. If ADB is not found, the software automatically downloads and configures Google's official platform-tools on startup.
2. **Polling**: It queries the device's battery level and charging status at a user-defined interval.
3. **Stopping Charge**: When the battery percentage reaches or exceeds your "Stop Charging Target" (e.g., 80%), the app runs a command (`dumpsys battery set status 1`) telling the Android system that it is in a non-charging state.
4. **Resuming Charge**: When the battery level drops to or below your "Resume Charging Target" (e.g., 70%), the app resets the battery controller (`dumpsys battery reset`), allowing the device to draw power and charge normally again.

---

## Key Features

- **Modern Flat Design**: A minimalist interface using warm pastel-lime and dark charcoal aesthetics.
- **Auto-Downloading ADB**: Automatically installs and configures ADB dependencies on startup if not already present on the PC.
- **Customizable Thresholds**: Adjustable sliders to set precise stop and resume charging percentages.
- **Windows Startup Integration**: Option to launch the regulator automatically when your computer starts.
- **Live Activity Log**: Displays timestamped events showing connection status, current level, and charging commands.

---

## Installation & Setup

1. Run the **`BatteryRegulatorSetup.exe`** installer.
2. Follow the setup wizard to install the application.
3. Connect your Android device to your computer via USB.
4. Ensure **USB Debugging** is enabled on your Android device (found under Developer Options).
5. Launch the application. It will automatically detect the device and begin regulating the battery.

---

## License

Developed by **VANTASEED**. For updates or contributions, visit our [GitHub page](https://github.com/VANTASEED).
