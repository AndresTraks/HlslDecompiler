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
	float3 t1 = 0;
	[unroll]
	for (int j = 0; j < 4; j++) {
		float t2 = i.blendindices[j];
		t0 += i.blendweight[j] * mul(i.position, bones[t2]);
		t1 += i.blendweight[j] * mul(i.normal.xyz, (float3x3)bones[t2]);
	}
	float t3 = tex2Dlod(heightMap, float4(i.texcoord.xy * heightUv + time, 0, 0)).x;
	float t4 = t3 * heightScale + t0.y;
	float4 t5 = mul(float4(t0.x, t4, t0.zw), worldViewProjection);
	o.position = t5;
	o.texcoord = i.texcoord.xy;
	o.texcoord1 = normalize(t1);
	o.fog = saturate(0.00999999978 * t5.w);

	return o;
}
