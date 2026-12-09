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
	float3 t1 = i.texcoord * rsqrt(abs(dot(i.texcoord, i.texcoord)));
	[loop]
	for (int i_ = 0; i_ < 2; i_++) {
		float3 t2;
		if (t0.y != 0) {
			t2 = step(1, t0.y) * -second.xyz;
		} else {
			t2 = -first.xyz;
		}
		float t3 = dot(t1, t2.zxy);
		float3 t4 = t2 + i.texcoord1;
		t2 = t4.zxy * rsqrt(abs(dot(t4.zxy, t4.zxy)));
		float t5 = abs(t1.x) >= 0 ? 0 : 1;
		if (t3 > 0) {
			t5 = pow(saturate(dot(t2, t1)), power);
		}
		t0 = t0 + float4(t5 * tint.x, 1, t5 * tint.yz);
	}
	return float4(t0.xzw + t1, 1);
}
