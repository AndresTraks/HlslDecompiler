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
	float4 t0 = 0;
	float3 t1 = normalize(i.texcoord);
	[loop]
	for (int i_ = 0; i_ < 2; i_++) {
		float3 t2;
		if (t0.y != 0) {
			t2 = -second.xyz * step(1, t0.y);
		} else {
			t2 = -first.xyz;
		}
		float t3 = dot(t1, t2.zxy);
		t2 = normalize(t2.zxy + i.texcoord1.zxy);
		float t4 = abs(t1.x) >= 0 ? 0 : 1;
		if (t3 > 0) {
			t4 = pow(saturate(dot(t2, t1)), power);
		}
		t0 = t0 + float4(t4 * tint.x, 1, t4 * tint.yz);
	}
	return float4(t0.xzw + t1, 1);
}
