float4x4 viewProj;
float3 lightPos[4];
float3 lightColor[4];
float4x4 world;
int lightCount;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 position : POSITION;
	float3 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 t0 = normalize(mul(i.normal.xyz, (float3x3)world));
	float3 t1 = mul(i.position, (float4x3)world);
	float3 t2 = 0;
	for (int j = 0; j < lightCount; j++) {
		float3 t3 = lightPos[j] - t1;
		float t4 = saturate(dot(t0, normalize(t3)));
		float t5 = dot(t3, t3) + 1;
		t2 += t4 * lightColor[j] / t5;
	}
	o.position = mul(float4(t1, 1), viewProj);
	o.color = t2;

	return o;
}
