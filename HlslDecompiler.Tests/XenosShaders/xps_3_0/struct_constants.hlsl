struct struct1
{
	float4 dir;
	float4 col;
};

struct1 lights[3];

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 3; i++) {
		float t1 = saturate(dot(lights[i].dir.xyz, texcoord));
		t0 += t1 * lights[i].col;
	}
	return t0;
}
