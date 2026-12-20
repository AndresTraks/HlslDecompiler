float4x4 wvp;
float4 lightPos[4];
float4 lightColor[4];
float4x4 world;
float4 ambient;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 color : COLOR;
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 t0 = mul(i.normal.xyz, (float3x3)world);
	float3 t1 = normalize(t0);
	float3 t2 = mul(i.position, (float4x3)world);
	float3 t3 = lightPos[3].xyz - t2;
	float t4 = length(t3);
	float t5 = max(dot(t1, t3 / t4), 0);
	float t6 = t4 * t4 * lightPos[3].w + 1;
	float3 t7 = lightPos[2].xyz - t2;
	float t8 = length(t7);
	float t9 = max(dot(t1, t7 / t8), 0);
	float t10 = t8 * t8 * lightPos[2].w + 1;
	float3 t11 = lightPos[1].xyz - t2;
	float t12 = length(t11);
	float t13 = max(dot(t1, t11 / t12), 0);
	float t14 = t12 * t12 * lightPos[1].w + 1;
	float3 t15 = lightPos[0].xyz - t2;
	float t16 = length(t15);
	float t17 = max(dot(t1, t15 / t16), 0);
	float t18 = t16 * t16 * lightPos[0].w + 1;
	o.color = float4(t17 * lightColor[0].xyz / t18 + ambient.xyz + t13 * lightColor[1].xyz / t14 + t9 * lightColor[2].xyz / t10 + t5 * lightColor[3].xyz / t6, 1);
	o.position = mul(i.position, wvp);
	o.texcoord = i.texcoord.xy;

	return o;
}
