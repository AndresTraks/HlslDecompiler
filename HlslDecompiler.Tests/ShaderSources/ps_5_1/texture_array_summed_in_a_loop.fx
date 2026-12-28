SamplerState s;
Texture2D t[4];

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 4; i++) {
		t0 += t[i].Sample(s, texcoord);
	}
	return t0;
}
