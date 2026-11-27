int selected;
float scale;

float4 main() : SV_Target
{
	float2 t0;
	float2 t1;
	switch (selected) {
		case 0:
			t0 = float2(1, 0);
			t1 = 1;
			break;
		case 32:
			t1 = float2(1, 3) + scale;
			t0 = scale * float2(1, 2);
			break;
		default:
			t0 = 0;
			t1 = float2(0, 1);
			break;
	}
	float t2 = t1.x;
	for (uint t3 = 0; t3 < 3; t3 = t3 + 1) {
		t2 = t2 + 0.0009765625 * scale;
	}
	return float4(selected > 10 ? t0 + float2(0.100000001, 0) : t0 + float2(0, 0.100000001), t2, t1.y);
}
