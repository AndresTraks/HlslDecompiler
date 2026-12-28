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
	for (int j = 0; j < 4; j++) {
		float t1 = saturate(dot(i.texcoord, normalize(lights[j].pos.xyz - i.texcoord1)));
		t0 += t1 * lights[j].color.xyz;
	}
	return float4(t0, 1);
}
