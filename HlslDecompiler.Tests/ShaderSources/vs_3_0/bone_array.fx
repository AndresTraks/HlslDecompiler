float4 bones[16];
float4x4 wvp;

struct VS_IN
{
	float4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : POSITION
{
	return mul(i.blendweight.x * bones[i.blendindices.x] + i.blendweight.y * bones[i.blendindices.y] + i.blendweight.z * bones[i.blendindices.z], wvp);
}
