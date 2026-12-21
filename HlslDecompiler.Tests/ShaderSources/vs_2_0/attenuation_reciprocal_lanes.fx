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

	float3 t0 = normalize(mul(i.normal.xyz, (float3x3)world));
	float3 t1 = mul(i.position, (float4x3)world);
	float3 t2 = ambient.xyz;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		float3 t3 = lightPos[i_].xyz - t1;
		float t4 = length(t3);
		float t5 = max(dot(t0, t3 / t4), 0);
		float t6 = t4 * t4 * lightPos[i_].w + 1;
		t2 += t5 * lightColor[i_].xyz / t6;
	}
	o.color = float4(t2, 1);
	o.position = mul(i.position, wvp);
	o.texcoord = i.texcoord.xy;

	return o;
}
