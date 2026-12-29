cbuffer C : register(b0)
{
	int mode;
	int count;
	float4 colors[8];
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	for (int i = 0; i < count; i++) {
		switch ((i + mode) & 3) {
			case 0:
				t0 += colors[i];
				break;
			case 1:
				t0 *= colors[i];
				break;
			case 2:
				t0 = max(t0, colors[i]);
				break;
			default:
				t0 -= texcoord.x * colors[i];
				break;
		}
	}
	return t0;
}
