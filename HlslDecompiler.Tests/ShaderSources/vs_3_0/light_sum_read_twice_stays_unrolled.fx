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

	float3 t0 = mul(i.normal.xyz, (float3x3)world);
	float3 t1 = normalize(t0);
	float3 t2 = mul(i.position, (float4x3)world);
	float3 t3 = lightPos[1] - t2;
	float3 t4 = lightPos[0] - t2;
	float t5 = saturate(dot(t1, normalize(t4)));
	float t6 = lightCount > 0 ? 1 : 0;
	float t7 = t6 < lightCount ? t5 * t6 + saturate(dot(t1, normalize(t3))) : t5 * t6;
	float t8 = lerp(t7, t7 + saturate(dot(t1, normalize(lightPos[2] - t2))), (((t6 < lightCount ? 2 : t6) < lightCount) ? 1 : 0) * ((t6 < lightCount) ? 1 : 0));
	float t9 = t6 < lightCount ? 2 : t6;
	float t10 = ((t6 < lightCount) ? 1 : 0) * ((t9 < lightCount) ? 1 : 0);
	float t11 = t10 * ((lerp(t9, 3, t10) < lightCount) ? 1 : 0) * saturate(dot(t1, normalize(lightPos[3] - t2)));
	o.position = mul(float4(t2, 1), viewProj);
	o.color = t8 + t11;
	o.color1 = (t8 + t11) * scale;

	return o;
}
