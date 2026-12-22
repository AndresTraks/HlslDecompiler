cbuffer C : register(b0)
{
	float4 tiling;
};

SamplerState s;
Texture2D splat;
Texture2DArray layers;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = layers.Sample(s, float3(i.texcoord * tiling.ww, 3)).xyz;
	float3 t1 = layers.Sample(s, float3(i.texcoord * tiling.xx, 0)).xyz;
	float3 t2 = layers.Sample(s, float3(i.texcoord * tiling.yy, 1)).xyz;
	float3 t3 = layers.Sample(s, float3(i.texcoord * tiling.zz, 2)).xyz;
	float4 t4 = splat.Sample(s, i.texcoord);
	float t5 = dot(t4, (float4)1);
	float4 t6 = t4 / t5;
	return float4(t1 * t6.x + t2 * t6.y + t3 * t6.z + t0 * t6.w, 1);
}
