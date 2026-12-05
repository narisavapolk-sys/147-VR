# 147VR — AI GATE SYSTEM (MANDATORY, ทุก agent: QwenWork / LUNA / Claude / OpenCode / AURA)

> อ่านก่อนรับงาน/ส่งต่องาน/push. GATE = จุดตรวจที่ต้องผ่าน + ลายเซ็นก่อนผ่านขั้นถัดไป.
> เหตุผล: หลาย agent แชร์ repo เดียว, เครื่อง 16GB freeze ง่าย, ต้องต่องานกันได้โดยไม่พัง + ไม่ push งานที่ยังไม่ proof.

## G0 — ก่อนแตะงาน (entry gate)
1. อ่าน `Docs/AI_TEAM/LOCK.md` → ดู holder; **รับ lock** (เขียน takeover: agent, task, scope, preflight RAM/process) ก่อนแก้ไฟล์ Unity
2. อ่าน `Docs/147VR_CURRENT_STATE.md` + `AGENTS.md` (anti-freeze + lighting recipe)
3. Preflight: `Get-Process Unity,UnityPackageManager,blender` ต้องไม่มี instance ซ้ำ + free RAM ≥6GB
4. **ห้าม** GUI PlayMode / GUI bake บน WipRoom (freeze) → ใช้ batchmode เท่านั้น (ดู AGENTS.md)

## G1 — Handoff gate (ทุกครั้งที่ส่งต่องาน)
ก่อนปล่อย lock ต้องบันทึกใน LOCK.md: ไฟล์ที่แก้ (exact paths) + หลักฐาน verify (log/dotnet/audit) + blocker + **next action ที่ agent ถัดไปทำได้ทันทีโดยไม่อ่าน chat**. ถ้าข้าม = งานต่อพัง.

## G2 — Verification gate (headless เท่านั้น)
งานต้องผ่านตามประเภท **ก่อน** ถือว่า "ทำเสร็จ":
| ประเภท | วิธี proof (headless) |
|---|---|
| Compile | `Unity_Safe_Batch_Launch.ps1 -LogName X` → grep `error CS` = 0 + exit 0 |
| กติกา/win-layer | `cd PoolPhysics/Tests; dotnet run -c Release -- rules\|nineball\|undo\|save\|policy` → ALL PASS |
| Runtime physics (OwnsPhysics/velocity) | batchmode `-executeMethod` probe (เช่น `Bay56BatchProbe.Run`) |
| EditMode tests | batchmode `-runTests -TestPlatform EditMode` → exit 0 (exit 2 = fail) |
| Lighting | batchmode `QuestLightingBake` + `LightmapUVAudit` (charts/ambient/UV2) + **owner eyeball** |
| In-engine loop (โหมดเล่นจริง) | **headless PlayMode harness scene** (`Assets/Tests/HarnessScenes/PoolHarness.unity`, โหลดเฉพาะ table+runner+controller) — ไม่ใช่ WipRoom |

## G3 — AAA/feel gate (owner-eyes, ห้าม AI เคลมเอง)
- **Look AAA** และ **physics feel** = ตาโม่งเท่านั้น (พี่ดู live viewport; ห้าม AI decode screenshot เป็นหลักฐาน)
- AI รายงานตัวเลข + ให้โม่งตัดสิน; **ห้ามเขียนว่า "AAA แล้ว/ดีขึ้น" โดยโม่งยังไม่คอนเฟิร์ม**

## G4 — PUSH gate (สำคัญ: peer-approval)
**ห้าม push** จนกว่าจะครบ **ทั้งหมด**:
1. G2 verification ครบตามประเภทงาน (log ยืนยัน, ไม่ใช่คำพูด)
2. **Quest IL2CPP build green** (`-batchmode -buildTarget Android -executeMethod` build) — ฟีเจอร์ใหม่ห้ามทำให้ build แดง
3. Tree hygiene: diff review ยืนยันว่า **ไม่ได้ลบ** lighting data / prefab / `ProjectSettings` / `Packages/manifest.json` ของ agent อื่นโดยบังเอิญ; ไม่มี secret; ไม่มี binary churn มโหฬาร
4. **Peer sign-off**: เอไอ/ที่ปรึกษา **อีกตัวที่ไม่ใช่ผู้เขียน** ต้อง review diff + อนุมัติ (ลายเซ็นใน LOCK.md หรือ PR comment) — ผู้เขียนอนุมัติตัวเองไม่ได้
5. **Fail ต้อง quarantine พร้อมเหตุผล** (ห้ามลบ/ข้าม test เงียบๆ) — เช่น snooker cue-identity assertion ที่ stale ต้องให้เจ้าของตัดสินใจ

**Push = แยก feature branch ก่อน** (`wip/<agent>-<task>`); merge เข้า `integration/*` เมื่อ G4 ครบ. ห้าม push ตรงตอน tree สกปรกจาก agent อื่น.

## Milestones สู่ "เล่นจริง AAA" (จาก council)
- **M0** สร้าง headless PlayMode harness (`PoolHarness.unity`) = ช่องทาง proof in-engine เดียวที่ไม่ freeze + snapshot dirty tree เป็น branch
- **M1** พิสูจน์ loop 6 โหมด in-engine (rack→shot→win→re-rack) ผ่าน harness — **ความเสี่ยงสูงสุด, ยังไม่มี proof**
- **M2** Quest IL2CPP build green
- **M3** menu/flow glue (เลือกโหมด→เล่น→win→กลับ)
- **M4** physics feel pass (headless tolerance + **owner-eyes**)
- **M5** lighting AAA (**owner-eyes**; อย่า re-bake ทั้งฉากจน gameplay ล็อก — มันคือตัว freeze)
- **M6** test suite เขียว + push readiness (G4)

## De-prioritize (เลื่อนได้)
multiplayer, โหมดเพิ่มนอก 6, ห้อง/โต๊ะเพิ่ม, haptics/sound/tutorial, cosmetic tablet menu, GI re-bake เกิน 3 hero frame

---
**สรุป flow:** G0 รับ lock → ทำ + G2 verify headless → G3 owner-eyes (look/feel) → G1 handoff → G4 peer-approve + build green → push. ไม่มีขั้นไหนข้ามได้.
