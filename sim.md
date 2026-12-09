SUMMARY: PASS. launched, still running, crash reports 0, steps 11 ok / 0 failed, expects 0 passed / 0 failed

app: com.duckyisc00l.thirstiest (ThirstiestTimeoftheYear)
simulator: iPhone SE C3904BA2-4991-4DDB-9E45-41B4ECD9719C
Mach-O 64-bit executable x86_64
com.duckyisc00l.thirstiest: 5241
launched (try 1)
## input steps
input tool: axe 1.6.0
screen: 375x667 points (steps may give X and Y in points or as 50%)
shot 0-menu
hold 272 110 0.3s
shot 1-house
swipe 115,150 -> 195,150
swipe 115,150 -> 195,150
swipe 115,150 -> 195,150
shot 2-walked
swipe 185,430 -> 185,560
swipe 185,430 -> 185,560
shot 3-looked
hold 62 500 0.4s
shot 4-use
hold 145 514 0.2s
shot 5-jump
hold 82 582 0.2s
shot 6-throw
hold 241 37 0.2s
shot 7-pause
hold 241 37 0.2s
shot 8-resumed
shot 9-later
recording: sim-steps.mp4, sim-steps.gif, sim-sheet.png (contact sheet; frames: 24 from recording)
RESULT: still running after 60s
## first distinct errors (app output, then system log)
sim-console.log:63: objc[5241]: Class LACUISecureTextField is implemented in both /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runtimes/iOS 26.2.simruntime/Contents/Resources/RuntimeRoot/System/Library/PrivateFrameworks/LocalAuthenticationCoreUI.framework/LocalAuthenticationCoreUI (0x1afb73638) and /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/Core
sim-console.log:64: objc[5241]: Class AKAlertImageURLProvider is implemented in both /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runtimes/iOS 26.2.simruntime/Contents/Resources/RuntimeRoot/System/Library/PrivateFrameworks/AuthKit.framework/AuthKit (0x120ecdc30) and /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runtimes/iOS 2
sim-console.log:65: objc[5241]: Class AKBiometricRatchetUtility is implemented in both /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runtimes/iOS 26.2.simruntime/Contents/Resources/RuntimeRoot/System/Library/PrivateFrameworks/AuthKit.framework/AuthKit (0x120ecfaa8) and /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runtimes/iOS
sim-console.log:66: objc[5241]: Class UIAccessibilityLoaderWebShared is implemented in both /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runtimes/iOS 26.2.simruntime/Contents/Resources/RuntimeRoot/System/Library/AccessibilityBundles/WebCore.axbundle/WebCore (0x1d1a4e328) and /Library/Developer/CoreSimulator/Volumes/iOS_23C54/Library/Developer/CoreSimulator/Profiles/Runti
sim-console.log:166: Failed to create agent because there is no valid NavMesh
## last lines of the app's output
UnityEngine.UIElements.UIElementsRuntimeUtility:RegisterEventSystem(Object)

Unloading 45 unused Assets / (80.6 MB). Loaded Objects now: 6159.
Memory consumption went from 254.2 MB to 173.6 MB.
Total: 196.791459 ms (FindLiveObjects: 1.859000 ms CreateObjectMapping: 0.215500 ms MarkObjects: 41.505667 ms  DeleteObjects: 153.140125 ms)

<color=yellow><b>No CrosshairPrefab was found.</b></color>
DoorDetectionLite:Start()

<color=yellow><b>No TextPrefab was found.</b></color>
UPDATE DOC
FPSInteractions:updateAtata()
FPSInteractions:Start()

BoxCollider does not support negative scale or size.
The effective box size has been forced positive and is likely to give unexpected collision geometry.
If you absolutely need to use negative scaling you can use the convex MeshCollider. Scene hierarchy path "house/Interior/Furniture/Table 3"
BoxCollider does not support negative scale or size.
The effective box size has been forced positive and is likely to give unexpected collision geometry.
If you absolutely need to use negative scaling you can use the convex MeshCollider. Scene hierarchy path "house/Interior/Furniture/Table 3"
Ended open
<openNarrator>d__32:MoveNext()
UnityEngine.SetupCoroutine:InvokeMoveNext(IEnumerator, IntPtr)

Fading
<closeNarrator>d__33:MoveNext()
UnityEngine.SetupCoroutine:InvokeMoveNext(IEnumerator, IntPtr)
<openNarrator>d__32:MoveNext()
UnityEngine.SetupCoroutine:InvokeMoveNext(IEnumerator, IntPtr)

Ended open
<openNarrator>d__32:MoveNext()
UnityEngine.SetupCoroutine:InvokeMoveNext(IEnumerator, IntPtr)

Fading
<closeNarrator>d__33:MoveNext()
UnityEngine.SetupCoroutine:InvokeMoveNext(IEnumerator, IntPtr)
<openNarrator>d__32:MoveNext()
UnityEngine.SetupCoroutine:InvokeMoveNext(IEnumerator, IntPtr)

## app's system log (last lines, full in sim-applog.log)
## where the time went
+0s start
+1s simulator booted by prep.sh
+9s signed
+9s booted, home screen up
+29s installed
+40s launched
+129s watched 60s
+129s input tool ready
+308s steps done
+327s recording turned into GIF and contact sheet
+335s logs read, done
### prep.sh (background, from job start)
[+3s] AXe ready: 1.6.0
[+8s] simulator C3904BA2-4991-4DDB-9E45-41B4ECD9719C: booting
[+12s] Pillow ready
[+207s] simulator booted
[+216s] frames.swift compiled
[+216s] all ready
