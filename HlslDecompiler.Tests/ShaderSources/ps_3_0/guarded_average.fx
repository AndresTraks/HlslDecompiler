float4 offsets[8] : register(c0);
float4 control : register(c8);
sampler2D source : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float2 t0 = 0;
	float4 t1 = 0;
	float2 t2 = float2(0, control.y);
	for (int i = 0; i < 8; i++) {
		float t3 = offsets[t0.y].w;
		if (t3 <= 0) {
			break;
		}
		float4 t4 = tex2Dlod(source, float4(offsets[t0.y].xy * control.x + texcoord, t2));
		t0 = float2(t0.x + t3, t0.y + 1);
		t1 = t1 + t3 * t4;
	}
	return t1 / max(t0.x, 0.0000999999975);
}
