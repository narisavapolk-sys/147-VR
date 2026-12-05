# 147VR — Project Rules (ทุกเอไอที่เปิดโฟลเดอร์นี้ต้องอ่านก่อนทำงาน)

> **GATE SYSTEM (บังคับ): อ่าน `Docs/AI_TEAM/147VR_GATE.md`** — G0 รับ lock → G2 verify headless → G3 owner-eyes (AAA/feel ห้าม AI เคลมเอง) → G1 handoff → **G4 push ต้องมี peer-AI/counsel approve + Quest build green**. ห้ามข้ามขั้น ห้าม push งานที่ยังไม่ proof.

โปรเจกต์: **147VR** — VR billiards/snooker AAA (Unity 6, URP, Quest) • เจ้าของ: โม่ง (สื่อสารไทย 95% + อังกฤษ 5% แบบ dev)

<!-- SKILLS-HUB v1 -->
## SKILLS HUB — MANDATORY ก่อนงานเกมทุกครั้ง
ก่อนเริ่มงาน Unity/C#/Blender/asset/rip/physics/VR-XR/shader/QA/publish/devlog-video ใด ๆ:
1. อ่านสารบบ `C:\Users\mongo\SkillsHub\SKILLS-HUB.md` (สร้างใหม่: `node C:\Users\mongo\SkillsHub\scan-skills.mjs`)
2. เลือกสกิลที่ description ตรงกับงาน แล้วประกาศ 1 บรรทัด **"Using skills: ..."** ก่อนลงมือ — ถ้าไม่มีตัวไหนตรง ให้บอก "skills-hub: no match" แล้วทำงานต่อปกติ
3. เรียกใช้ได้เลยโดยไม่ต้องติดตั้งซ้ำ: เปิดไฟล์ `path` ในสารบบแล้วทำตาม SKILL.md นั้น (ไฟล์ WSL อ่านผ่าน `\\wsl.localhost\Ubuntu\...`)
4. สกิลที่มีสคริปต์: อ่านสคริปต์ก่อนรันเสมอ • ฟรีเท่านั้น • ห้าม sudoเงียบ • ห้าม publish/upload
<!-- /SKILLS-HUB -->

## กติกา 147VR สำคัญ (สรุปจากเจ้าของงาน)
- Asset ต้อง **rip จากเกมจริงเท่านั้น** — ห้ามสร้าง geometry เอง (texture เองได้เมื่อไม่มีในไฟล์ rip)
- ยืนยัน placement ทุกครั้งด้วย **rendered image** ไม่ใช่ตัวเลข transform อย่างเดียว
- ห้ามแก้ Unity scene ผ่าน GUI unattended — สร้าง Editor MenuItem ให้โม่งคลิกขั้นสุดท้ายเอง
- งานหนัก/เสี่ยง: เสนอแผนขออนุมัติก่อน แล้ว autonomous iterate จาก screenshot
- Blender GUI เปิดอยู่: เขียนไฟล์ .blend เมื่อ Blender ปิดเท่านั้น + backup ก่อน
- Unity batchmode ห้ามรันตอน RAM ต่ำ/Library เย็น — ใช้ Logs/editor_cmd.txt + ToolRunner

## GRAPHICS API — STRICT PROJECT RULE
- **DX11 ONLY:** Always launch `147 VR` using `Open_147VR_D3D11.bat` (`-force-d3d11`). Never switch to D3D12/Auto or remove this flag unless the project owner explicitly authorizes a controlled test.
- This rule applies to every AI agent, developer, Unity MCP tool, automation, and helper script. Do not start a second Unity Editor instance for the same project.
- Reason: on 2026-11-28, repeated Unity/Windows graphics-stack crashes were observed; a DX11 relaunch successfully loaded `147VR_MainScene_WipRoom.unity` and became responsive. This is a stability workaround, not a proven root-cause diagnosis.
- Read `UNITY_GRAPHICS_POLICY.md` before changing launch settings, graphics APIs, XR runtime, or graphics-related project configuration.

## Luna-only startup contract (ChatGPT / Luna)
- **Luna MUST read `LUNA_ONLY.md` at the start of every 147 VR session and follow its mandatory MCP startup, verification, isolation, and project-safety rules.**
- This section is exclusively for Luna. It does not authorize or instruct other AI agents to use Luna's endpoint or modify Luna's settings.

## ASSET IMPORT STANDARD — MANDATORY FOR ALL AGENTS
- Before importing, renaming, modifying, or placing any external asset, read `Assets/AAA/Documentation/147VR_ASSET_IMPORT_STANDARD.md`.
- Apply the `147VR_` project naming convention to project-owned copies and scene-facing objects.
- Preserve the original source package and record original filenames, source game/creator, URL, license, attribution, and modifications in the import manifest.
- Never falsify, remove, or conceal provenance, authorship, ownership, or license information. A project prefix is for organization only and does not grant usage rights.
- If source or license rights are unknown, stop before commercial use or redistribution and report the missing information.
- Validate mesh, UVs, normals, scale, pivot, materials, textures, dependencies, and scene placement before saving.

## UNITY VERIFICATION WITHOUT FREEZING — MANDATORY (ทุก agent: QwenWork / LUNA / Claude / OpenCode / MCP)
> เหตุผล: บนเครื่อง 16 GB นี้ การเปิด **GUI PlayMode บน `147VR_MainScene_WipRoom.unity`** (~1,676 objects) ทำให้ free RAM ร่วง <1 GB, unity-editor-MCP timeout, และ **เคยบังคับให้ hard reset 2 ครั้ง (2026-12-05)** — ห้ามทำซ้ำ
- **ห้ามเข้า GUI PlayMode บน WipRoom/scene เต็ม** เพื่อ verify compile / physics / rules เด็ดขาด ใช้ทางเลือก headless ตามนี้แทน:
  1. **Compile check** → batchmode gate: `Docs/AI_TEAM/Tools/Unity_Safe_Batch_Launch.ps1 -LogName <X>` (ไม่มี `-executeMethod`) แล้ว grep log หา `error CS` + ต้อง exit code 0 (incremental ใช้ ~7–20s เมื่อ Library อุ่น)
  2. **ค่า runtime (OwnsPhysics / velocity / ต่อ bay)** → batchmode `-executeMethod` headless probe (ตัวอย่างจริง: `VR147.EditorTools.Bay56BatchProbe.Run` → `Logs/Bay56_Physics_Probe.txt`) — ไม่ render, ไม่ PlayMode, **ไม่ flush scene**
  3. **Logic กติกา/win-layer (10-ball/Rotation/Straight/ChineseKiller/nine)** → `cd PoolPhysics/Tests; dotnet build -c Release; dotnet run -c Release -- rules|nineball|undo|save|policy` (rules อยู่ใน `Assets/PoolPhysics/Sim/` = pure C#, ไม่มี UnityEngine)
  4. **EditMode tests** → batchmode `-RunTests -TestPlatform EditMode` (จบเอง exit 0=ผ่าน/2=fail; ปลอดภัย ไม่ flush)
- **ถ้าจำเป็นต้อง PlayMode จริง (เช่น PlayMode tests 5+2):** ใช้ **scene เบา 1–2 bay เท่านั้น**, ปิด Defender real-time ก่อน (`147VR_Defender_quiet.ps1`), free RAM **≥6 GB** (check `Get-CimInstance Win32_OperatingSystem` ก่อนเปิด), มีโม่งดูสด, และ **save/ปิด scene ที่ dirty ก่อน** — ห้าม PlayMode ทั้ง WipRoom
- **การเปิด GUI editor = re-serialize scene ที่ dirty ลงดิสก์อัตโนมัติ** (WipRoom mtime เปลี่ยน 2 ครั้งโดยไม่มีใครสั่ง save) → ทำ verification ผ่าน batchmode ให้มากที่สุด; ถ้าเปิด GUI แล้ว scene dirty ให้ stash/revert ก่อน domain reload
- **Preflight ก่อนแตะ Unity หนักเสมอ:** `Get-Process Unity,UnityPackageManager,blender` (ต้องไม่มี instance ซ้ำ) + free RAM ≥6 GB; ถ้าต่ำกว่า → ปิด Blender/Chrome/แอปหนักก่อน หรือเลื่อนงาน
- **100% disk บนเครื่องนี้มักเกิดจาก Defender QuickScan (MsMpEng)** → ใช้ exclusion dev-folder (มี script `147VR_Defender_quiet.ps1`) ไม่ใช่ปิด Defender ถาวร

## LIGHTING BAKE — MANDATORY SAFE METHOD (ทุก agent, ใช้ตอนแต่งฉาก/ลงของใหม่แล้วต้อง re-bake)
> ห้ามเปิด GUI แล้วกด "Generate Lighting" บน WipRoom (bake หนัก = freeze). ใช้ batchmode ผ่าน `Assets/Editor/QuestLightingBake.cs`:
- **Setup cheap:** `Unity_Safe_Batch_Launch.ps1 -LogName L -ExecuteMethod "QuestLightingBake.Setup"` → ตั้ง res/512/samples + ให้แค่ 6 bay TournamentTableLight cast baked soft shadow (light)
- **Bake:** `-ExecuteMethod "QuestLightingBake.BakeStatic"` → 61 Baked + 6 Mixed, ProgressiveGPU, **ไม่ save ก่อน bake (abort-safe)**; RAM ~11GB ไม่ freeze (พิสูจน์ 2026-12-05)
- **ถ้า bake หนักเกิน/ค้าง:** kill Unity ได้ — ไฟล์ scene ไม่พัง (ยังไม่ save) แล้วใช้ `QuestLightingBake.RealtimeFallback` ให้ scene สว่าง/buildable ชั่วคราว
- **ความละเอียด:** `BakeStatic` ใช้ res ตาม Setup (ปัจจุบัน 4 = placeholder เบลอ) → ก่อน final ให้ยก `lightmapResolution` เป็น 12–16 แล้ว re-bake (ยัง batchmode ปลอดภัย)
- หลัง bake ทุกครั้ง: โม่ง eyeball ใน Unity (ห้าม decode screenshot ให้ดู) + รัน `check_project.py` + probe แสง/UV