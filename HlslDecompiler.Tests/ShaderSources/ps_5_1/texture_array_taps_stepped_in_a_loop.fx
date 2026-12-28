SamplerState s;
Texture2D t[6];

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = t[0].Sample(s, texcoord);
	[unroll]
	for (int i = 1; i < 6; i++) {
		t0 += t[i].Sample(s, 0.00999999978 * i + texcoord);
	}
	return 0.166666672 * t0;
}
