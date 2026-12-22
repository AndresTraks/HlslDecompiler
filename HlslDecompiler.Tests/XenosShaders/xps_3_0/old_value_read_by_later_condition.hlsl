float4 first : register(c4);
float4 second : register(c5);
float4 tint : register(c6);
float power : register(c7);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float t0 = 0;
	float3 t1 = 0;
	float3 t2 = normalize(i.texcoord);
	[loop]
	for (int i_ = 0; i_ < 2; i_++) {
		float3 t3;
		if (t0 != 0) {
			t3 = -second.xyz * step(1, t0);
		} else {
			t3 = -first.xyz;
		}
		float t4 = dot(t2, t3.zxy);
		t3 = normalize(t3.zxy + i.texcoord1.zxy);
		float t5 = abs(t2.x) >= 0 ? 0 : 1;
		if (t4 > 0) {
			t5 = pow(saturate(dot(t3, t2)), power);
		}
		t0++;
		t1.x += t5 * tint.x;
		t1.yz += t5 * tint.yz;
	}
	return float4(t1 + t2, 1);
}
