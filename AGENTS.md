# AGENTS.md — Project Guidelines for AI Agents

## 1. Repository Structure & Relative Paths
- **저장소 루트 경로**: `./` (`C:\Users\User\Projects\MyGame\Antigravity`)
- **Unity 프로젝트 폴더 상대 경로**: `./Unity` (`Unity/Assets`, `Unity/Packages`, `Unity/ProjectSettings` 포함)
- **기획 및 문서 폴더 상대 경로**: `./Docs` (기획서, 시스템 설계, 아키텍처 및 기술 문서)
- **에이전트 설정 경로**: `./.agents` (Antigravity 전용 `rules/`, `skills/`, `workflows/`)
- **Graphify 산출물 경로**: `./graphify-out` (코드 분석 및 지식 그래프 산출물, Git 추적 제외)

## 2. Unity & C# Coding Conventions
- **Naming**:
  - Namespace, Class, Struct, Enum, Interface, Method, Property: `PascalCase` (인터페이스는 `I` 접두사)
  - Private / Serialized Field: `_camelCase`
  - Local Variable, Parameter: `camelCase`
- **Encapsulation**:
  - Inspector 노출이 필요한 필드는 `public` 대신 `[SerializeField] private`를 기본으로 사용합니다.
  - 외부 접근이 필요한 경우 프로퍼티(`public Type Prop => _prop;`)로 노출합니다.
- **Performance & Lifecycle**:
  - `Update()`, `FixedUpdate()`, `LateUpdate()` 내부에서 `GetComponent`, `Find`, LINQ, 문자열 결합 등 매 프레임 GC Allocation이나 오버헤드를 유발하는 호출을 금지합니다.
  - 컴포넌트 참조는 `Awake()` 또는 Inspector 직렬화를 통해 캐싱합니다.
  - 이벤트 구독(`+=`) 시 반드시 `OnDisable()` 또는 `OnDestroy()`에서 구독 해제(`-=`)를 구현합니다.

## 3. Unity Assets, Safety & Approval Rules
- **승인 필수 제한 사항**: `Unity/Packages`, `Unity/ProjectSettings`, 장면(`.unity`), 프리팹(`.prefab`) 및 에셋의 변경이나 삭제는 **반드시 사용자의 사전 승인**을 받은 후에만 수행하며, 승인 없이 임의로 수정·삭제하지 않습니다.
- `Unity/Assets/` 하위 파일이나 폴더를 생성·이동·이름 변경·삭제할 때 반드시 대응하는 `.meta` 파일이 함께 처리되어야 합니다 (GUID 깨짐 방지).
- `.unity` (Scene) 및 `.prefab` 파일을 텍스트로 직접 수정할 때는 직렬화 구조와 GUID 참조가 손상되지 않도록 극도로 주의하며, 가급적 C# 스크립트나 공식 Unity CLI/MCP 도구를 통해 조작합니다.
- `Unity/Library/`, `Unity/Temp/`, `Unity/Obj/` 등 자동 생성 폴더는 직접 수정하지 않습니다.

## 4. Workflow, Verification & Ponytail Decision Ladder
- **Graphify 우선 탐색**: `graphify-out/graph.json` 그래프가 존재하면 전체 코드 파일을 무작정 탐색(`grep`/전체 읽기)하기 전에 `graphify query`, `graphify path`, `graphify explain` 등으로 관련 범위와 참조 관계를 먼저 좁힙니다.
- **문서 및 구조 확인**: 기능 구현 전 `./Docs` 내 관련 문서와 기존 아키텍처를 먼저 확인합니다.
- **Unity 실행 검증 필수**: 코드나 설정을 변경한 후에는 작업을 끝내기 전에 반드시 **Unity 컴파일 상태, Console 로그(오류 유무), Play Mode 실행 결과**를 확인하여 검증 기준을 통과했는지 확인합니다.
- **최소주의 사다리 (Ponytail Ladder)**: 새 코드를 작성하기 전 아래 순서대로 검토하여 가장 먼저 충족되는 단순한 해법을 선택합니다.
  1. **필요성 확인 (YAGNI)**: 요청하지 않은 기능·옵션·확장성 코드는 작성하지 않습니다.
  2. **기존 코드 재사용**: 프로젝트 내 이미 구현된 헬퍼, 컴포넌트, 패턴이 있다면 그대로 재사용합니다.
  3. **표준/내장 기능 우선**: C# `.NET` 표준 라이브러리나 Unity 기본 API/컴포넌트로 해결 가능하면 커스텀 구현을 만들지 않습니다.
  4. **설치된 패키지 활용**: 사소한 기능을 위해 새로운 외부 의존성을 추가하지 않습니다.
  5. **최소 구현**: 한 줄 또는 작동하는 최소한의 직관적인 코드로 해결하되, 에러 처리·데이터 무결성·기존 호출부 호환성은 생략하지 않습니다.
