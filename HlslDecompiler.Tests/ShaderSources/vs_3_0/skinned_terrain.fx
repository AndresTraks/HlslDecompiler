float4x4 bones[20];
float4x4 worldViewProjection;
float heightScale;
float2 heightUv;
float time;
sampler2D heightMap : register(s0);

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
	float4 blendweight : BLENDWEIGHT;
	int4 blendindices : BLENDINDICES;
};

struct VS_OUT
{
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float fog : FOG;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 t0 = 0;
	for (int i_ = 0; i_ < 4; i_++) {
		t0 += i.blendweight[i_] * mul(i.position, bones[i.blendindices[i_]]);
	}
	float3 t1 = 0;
	for (int j = 0; j < 4; j++) {
		t1 += i.blendweight[j] * mul(i.normal.xyz, (float3x3)bones[i.blendindices[j]]);
	}
	float t2 = tex2Dlod(heightMap, float4(i.texcoord.xy * heightUv + time, 0, 0)).x;
	float t3 = t2 * heightScale + t0.y;
	float4 t4 = mul(float4(t0.x, t3, t0.zw), worldViewProjection);
	o.position = t4;
	o.texcoord = i.texcoord.xy;
	o.texcoord1 = normalize(t1);
	o.fog = saturate(0.00999999978 * t4.w);

	return o;
}
