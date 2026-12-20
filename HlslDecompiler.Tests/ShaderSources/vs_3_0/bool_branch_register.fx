bool useMorph : register(b0);
float4x4 viewProj : register(c0);
float4 morph : register(c4);
float3 eye : register(c5);
sampler2D heightMap : register(s0);

struct VS_OUT
{
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	float2 t0 = position.xy * morph.z;
	float t1 = tex2Dlod(heightMap, float4(t0, 0, 0)).x * morph.w;
	float2 t2;
	if (useMorph) {
		float t3 = saturate((distance(float3(position.x, t1, position.y), eye) - morph.x) / morph.y);
		t2 = lerp(position.xy, 2 * floor(0.5 * position.xy), t3);
	} else {
		t2 = position.xy;
	}
	o.position = mul(float4(t2.x, t1, t2.y, 1), viewProj);
	o.texcoord = t0;
	o.texcoord1 = t1;

	return o;
}
