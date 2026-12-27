cbuffer C : register(b0)
{
	int mode;
	int count;
	float4 colors[8];
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	for (int t1 = 0; t1 < count; t1++) {
		switch ((t1 + mode) & 3) {
			case 0:
				t0 += colors[t1];
				break;
			case 1:
				t0 *= colors[t1];
				break;
			case 2:
				t0 = max(t0, colors[t1]);
				break;
			default:
				t0 -= texcoord.x * colors[t1];
				break;
		}
	}
	return t0;
}
