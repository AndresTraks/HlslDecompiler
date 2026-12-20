struct struct1
{
	float4 pos;
	float4 color;
};

struct1 lights[4] : register(c0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = 0;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		float3 t1 = normalize(lights[i_].pos.xyz - i.texcoord1);
		float t2 = saturate(dot(i.texcoord, t1));
		t0 += t2 * lights[i_].color.xyz;
	}
	return float4(t0, 1);
}
