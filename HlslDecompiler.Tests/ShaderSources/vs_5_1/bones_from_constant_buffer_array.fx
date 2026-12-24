struct Bone
{
	float4x4 m;
};

ConstantBuffer<Bone> bones[16] : register(b0, space1);

struct VS_IN
{
	float4 position : POSITION;
	uint2 blendindices : BLENDINDICES;
	float blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	return (1 - i.blendweight) * mul(i.position, bones[i.blendindices.y].m) + i.blendweight * mul(i.position, bones[i.blendindices.x].m) + mul(i.position, bones[3].m);
}
