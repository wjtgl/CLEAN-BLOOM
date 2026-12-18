Clean Bloom | 512 × 512 RGBA
Base.png 위에 Fill.png(색상 조절용) 또는 Mint, Yellow, Orange, Coral 중 하나를 같은 크기와 중심으로 겹치세요. 꽃 아래는 비워 두었습니다.
중앙 숫자는 별도 UI로 올립니다. 512 기준 글자 크기 70, 색 #064D43. Preview.png는 배치 예시입니다.
Unity uGUI 예시
Sprite (2D and UI), Mesh Type Full Rect, 중심 Pivot (0.5, 0.5).
게이지 Image Type Filled / Radial 360 / Origin Top / Clockwise ON.
남은 비율이 줄면 오른쪽에 색이 남고 끝점이 반시계로 이동합니다.
fillAmount = Mathf.Clamp01(secondsLeft / 300f);
숫자는 남은 초를 올림한 뒤 분과 초를 각 두 자리로 표시하세요.
