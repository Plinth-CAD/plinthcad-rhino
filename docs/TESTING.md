# Manual test plan: Plinth for Rhino and Grasshopper (0.1.0-alpha)

CI proves the code builds and the logic passes unit tests. It cannot run Rhino, so every alpha needs this check by hand on **macOS and Windows** before any release. Use a scratch Rhino document, never one you care about.

## 0. Get the package
Download the `yak-packages` artifact from the latest green **Build** run on `main` (Actions tab), unzip, and install `PlinthForRhino-<version>.yak`:

- In Rhino 8 run `PackageManager`, or from a terminal: `yak install PlinthForRhino-<version>.yak` using the `yak` that ships with Rhino.
- Restart Rhino completely.
- Do not use Plinth production for the first pass: run a local Plinth stack and start Rhino with `PLINTH_URL=http://localhost:8090` in its environment (launch Rhino from a terminal on macOS: `open -a` does not pass variables, so start `/Applications/Rhino\ 8.app/Contents/MacOS/Rhinoceros` from the terminal with the variable set).

## 1. Plugin loads
1. Command line: type `PlinthSend`. **Expect:** the command exists and prompts "Select objects to send to Plinth".
2. `PlugInManager` lists **PlinthRhino** as loaded, no error on startup.

## 2. PlinthSend, happy path (local stack)
1. In a scratch document draw a box and a circle, put them on two layers.
2. Run `PlinthSend`, select both, Enter.
3. **Expect:** a dialog "Send 2 selected objects to Plinth?" naming the file name, its size, the server host and what is sent. OK continues; Cancel stops with nothing sent.
4. **Expect (local stack):** no browser sign-in, command line shows `Plinth: Preparing upload... Uploading... Converting...`, then your browser opens the new document in Plinth.
5. **Look for:** both objects present, layers preserved, units correct, document name is the Rhino file name.
6. Note: a local stack on the Free plan can refuse with "Workspace document limit reached"; the command line should say so and print the plans URL. That is the correct behavior.

## 3. PlinthSend, edge cases
- Select nothing, press Enter: command ends cleanly.
- Cancel in the dialog: no file in the temp folder, no browser, nothing in Plinth.
- Stop the Plinth stack, run again: a readable error, Rhino stays responsive.
- A selection with a block instance: confirm the block arrives in Plinth.
- Large selection (> 50 MB): upload works or fails with the plan-limit message.

## 4. Sign-in (hosted or staging server only)
Point `PLINTH_URL` at staging (`https://formyra-stage.agenttoolkit.ai`). **Expect:** browser opens the Plinth sign-in and consent screen naming "Plinth for Rhino"; after approving, the tab says "You can close this tab"; Rhino finishes the send. Deny it: Rhino reports "Sign-in was cancelled." Leave it alone for 3 minutes: "Sign-in was not finished in time."
Never test against production until the release gate in the plan passes.

## 5. Grasshopper
1. Open Grasshopper. **Expect:** a **Plinth Send** component under Params > Util.
2. Build: Box (or any Brep) into **Geometry**, a Boolean Toggle into **Send**, Panels on **Status** and **URL**.
3. Toggle true. **Expect:** consent dialog, then status "Sending..." and finally "Sent." with a URL; browser opens the document.
4. Leave the toggle true and change the geometry: **expect no second send** (it sends once per false-to-true change).
5. Toggle false then true again: a second send, a second document.
6. No geometry connected: status "Nothing to send: connect geometry."

## 6. What to report
Rhino version, OS, what you did, what the command line / status said, and whether the document arrived. Do not paste tokens.
