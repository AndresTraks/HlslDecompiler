float4x4 viewProj;
float3 lightPos[4];
float4x4 world;
float lightCount;
float scale;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 position : POSITION;
	float4 color : COLOR;
	float4 color1 : COLOR1;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 t0 = normalize(mul(i.normal.xyz, (float3x3)world));
	float3 t1 = mul(i.position, (float4x3)world);
	float t2 = 0;
	for (int j = 0; j < lightCount; j++) {
		t2 += saturate(dot(t0, normalize(lightPos[j] - t1)));
	}
	o.position = mul(float4(t1, 1), viewProj);
	o.color = t2;
	o.color1 = t2 * scale;

	return o;
}
