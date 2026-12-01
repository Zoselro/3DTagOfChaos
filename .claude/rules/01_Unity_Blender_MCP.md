# Unity MCP 사용 규칙

Unity MCP 서버는 Cloudflare 임시 터널(trycloudflare.com)로 열려 있어서, 터널을 다시 켤 때마다 주소가 바뀝니다.
Claude Code는 세션을 시작할 때만 `.mcp.json`을 읽기 때문에, 세션 도중에 주소가 바뀌면 `mcp__unityMCP__*` 도구가 끊깁니다.

**`mcp__unityMCP__*` 도구가 연결되지 않았거나 실패하면 `tools/mcp.py`를 Bash로 실행해서 Unity MCP를 사용하세요.**
이 스크립트는 실행할 때마다 `.mcp.json`에서 주소를 새로 읽습니다.

```bash
python3 tools/mcp.py set-url <새 주소>/mcp           # 주소 변경 (.mcp.json 갱신)
python3 tools/mcp.py ping                            # 연결 확인
python3 tools/mcp.py tools                           # 도구 목록
python3 tools/mcp.py schema manage_gameobject        # 도구 입력 스키마 확인
python3 tools/mcp.py call manage_scene '{"action":"get_active"}'
python3 tools/mcp.py call create_script @args.json   # 인자를 파일로 전달
python3 tools/mcp.py resources                       # 리소스 목록
python3 tools/mcp.py read mcpforunity://instances    # 리소스 읽기
```

- 도구를 호출하기 전에 `schema`로 인자 형식을 확인하세요.
- 연결이 안 되면(cannot reach / 502 / 530) 터널이 꺼졌거나 주소가 바뀐 것입니다. 사용자에게 새 주소를 받아 `set-url` 후 커밋·푸시하세요.
- 사용자가 새 주소를 주면 `set-url`로 `.mcp.json`을 갱신하고 현재 작업 브랜치에 커밋·푸시하세요(`main`에 올리지 않습니다).
- 다른 서버를 쓰려면 `--server <이름>` 또는 `--url <주소>`를 붙이세요.