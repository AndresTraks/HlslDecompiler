float4 offsets[8] : register(c0);
float4 control : register(c8);
sampler2D source : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	float t1 = 0;
	float2 t2 = float2(0, control.y);
	for (float t3 = 0; t3 < 8; t3 = t3 + 1) {
		float t4 = offsets[t3].w;
		if (t4 <= 0) {
			break;
		}
		float4 t5 = tex2Dlod(source, float4(offsets[t3].xy * control.x + texcoord, t2));
		t0 = t0 + t4 * t5;
		t1 = t1 + t4;
	}
	return t0 / max(t1, 0.0000999999975);
}
