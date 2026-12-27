float4 offsets[8] : register(c0);
int taps : register(c8);
sampler2D s : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	float t1 = 0;
	for (int i = 0; i < taps; i++) {
		float2 t2 = texcoord + offsets[i].xy;
		float4 t3 = tex2D(s, t2);
		float t4 = t3.w * offsets[i].z;
		t0 += t3 * t4;
		t1 += t4;
	}
	return t0 / max(t1, 0.0000999999975);
}
