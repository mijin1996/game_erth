## Context

개념편(mijin1996/개념편.md)의 5단계 데이터 계층(DataSource → DTO → Mapper → Model → Repository)과
Service 계층, Result 패턴, SOLID를 Unity 프로젝트에 그대로 적용한다.

## Decisions

### 1. 어셈블리 = 계층
| 어셈블리 | 참조 | 내용 |
|---|---|---|
| Erth.Domain | 없음 (noEngineReferences) | Model(record) · Service · Repository 인터페이스 · Result · 에러 enum |
| Erth.Data | Domain, UnityEngine | DTO(JsonUtility) · DataSource · Mapper(확장 메서드) · Repository 구현 |
| Erth.Presentation | Domain, Data, Input System, URP, uGUI | MonoBehaviour 뷰 · 입력 · 연출 · GameBootstrap |
| Erth.Tests.EditMode | Domain, Data | NUnit (AAA, 가짜 DataSource·World) |

Domain이 Unity를 참조하지 못하게 막아, 규칙은 언제나 엔진 없이 테스트된다.

### 2. 실패는 두 종류
- 데이터 실패(Repository): `ConfigError`(NotFound·InvalidJson·MissingSection), `SaveError`(NotFound·Corrupt·WriteFailed)
- 규칙 실패(Service): `BuildError`, `WalletError`, `MagicError`
둘 다 `Result<T, E>`(sealed record Success/Failure)로 돌려주고 화면은 switch 패턴 매칭으로 처리한다.

### 3. 마법 규칙은 Domain, 모양·연출은 Presentation
- `MagicService.Learned / MaxMana / Cast / Strike` — 배우기·마나·시전 판정·조합 판정 (테스트됨)
- `ElementMark` 엔티티가 표식과 만료 시간을 지킨다. 다른 속성이 오면 조합을 돌려주고 스스로 지워진다
- 모양별 마법: 추상 클래스 `SpellProjectile`(이동·수명·충돌) ← `BoltSpell` / `PiercingSpell` ← `WaveSpell`, `ShardSpell` (is-a)
- `SpellCaster` = 팩토리 메서드(SpellShape → 구현), 낙뢰는 즉시형이라 투사체가 아님
- 조합: `IComboEffect` 전략 + `ComboEffects` 등록부 (새 조합 모양은 한 줄 추가, OCP)

### 4. 입력 = 합성(Composite) + 전략
`IInputSource`(키보드·패드·마우스·터치)를 `CompositeInput`이 합쳐 `PlayerCommands` 값 하나를 만든다.
AI(`AiCompanionInput`)와 온라인(`RemoteInput`)도 같은 `IPlayerInput`이라 PlayerController는 누가 조작하는지 모른다.

### 5. Game = 퍼사드, GameBootstrap = 조립 지점
구체 Repository는 GameBootstrap에서만 `new` 한다. Game은 인터페이스만 받아 Service를 만들고 화면 시스템을 잇는다.

## Risks / Trade-offs
- C# 9 record는 Unity에서 `IsExternalInit` 정의가 필요 → Domain에 internal로 둠. 다른 어셈블리에서는 `with` 대신 `With(...)` 메서드를 쓴다
- JsonUtility는 record·프로퍼티를 못 읽음 → DTO 분리가 필수 (오히려 계층 분리의 근거)
- 이 환경에는 C# 컴파일러가 없어 Unity에서 첫 컴파일 확인이 필요
