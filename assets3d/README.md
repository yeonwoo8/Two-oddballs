# assets3d: Blender 생성 스크립트

모델은 손으로 만들지 않고 Python(bpy) 스크립트로 생성한다. 수치를 바꿔 다시 돌리면 같은 규칙으로 다시 만들어진다.
규칙은 **Two Oddballs 아트 스타일 가이드** 문서를 따른다 (팔레트 32칸, 플랫 셰이딩, 윗면 `_light`/아랫면 `_dark`, 삼각형 예산, 축·원점·이름).

## 실행

Blender 5.3 (winget `BlenderFoundation.Blender`).

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python assets3d/tools/gen_blob.py
```

- FBX는 `Assets/_Project/Art/Models/<폴더>/`에 바로 나간다. Unity가 임포트하면 `PaletteModelPostprocessor`가 `M_Palette` 연결, 애니메이션(Characters만), 콜라이더(Ship만)를 처리한다.
- `.blend` 원본은 `assets3d/Source/`에 저장된다 (Blender로 열어 확인·수정용. 고친 내용은 스크립트에 반영해야 다음 생성 때 남는다).
- 출력 마지막 줄 `EXPORTED ... tris=N`으로 삼각형 예산을 확인한다.

## 스크립트

| 스크립트 | 출력 | 삼각형 | 메모 |
|---|---|---|---|
| `common.py` | | | 팔레트 이름, 부품(구·원기둥·상자·고리), 눈·볼터치, 리지드 리그, 애니메이션, FBX 내보내기 |
| `gen_blob.py` | `Characters/SK_Blob.fbx` | 1,098 | 기본 괴물(꼬마 외계인): 돔 머리 + 촉수 다리 넷 + 눈 셋 + 등 크리스탈. 뼈 Root/Body/Gem/Leg_FL·FR·BL·BR, 클립 Idle·Run·Hit·Death |
| `gen_fusion_orb.py` | `Props/SM_FusionOrb.fbx` | 200 | 합체 구체. g_pink + g_aqua 소용돌이, 눈 |
| `gen_heal_capsule.py` | `Props/SM_HealCapsule.fbx` | 264 | 회복 아이템. 발광 십자 |
| `gen_ship_exterior.py` | `Ship/SM_Ship_Exterior.fbx` | 880 | 착륙한 우주선 외관. 입구 경사로 = 정면 |

## 축 (2026-11-30 테스트 내보내기로 확인)

Blender에서 정면 -Y, 위 +Z, 캐릭터 오른손 -X → FBX Forward -Z / Up Y, Apply Transform → Unity 정면 +Z, 오른손 +X, 위 +Y.
뼈 애니메이션 키는 뼈 로컬 공간이다: 위를 향한 뼈는 (X, Y, Z) = (세계 X, 위, 정면 쪽). 스케일은 (폭, 키, 폭).
