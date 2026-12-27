cbuffer Skin : register(b0)
{
	float4x4 bones[48];
	float4x4 viewProj;
};

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
	uint4 blendindices : BLENDINDICES;
	float3 blendweight : BLENDWEIGHT;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4x4 t0 = bones[i.blendindices.x] * i.blendweight.x + bones[i.blendindices.y] * i.blendweight.y + bones[i.blendindices.z] * i.blendweight.z + bones[i.blendindices.w] * (1 - i.blendweight.x - i.blendweight.y - i.blendweight.z);
	o.sv_position = mul(mul(i.position, t0), viewProj);
	o.normal = mul(i.normal, (float3x3)t0);

	return o;
}
