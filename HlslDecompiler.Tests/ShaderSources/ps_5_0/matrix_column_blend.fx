float3x4 bones[4];

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(PS_IN i) : SV_Target
{
	return float4(i.blendweight.x * (i.texcoord.x * transpose(bones[i.blendindices.x])[0].xyz + i.texcoord.y * transpose(bones[i.blendindices.x])[1].xyz + i.texcoord.z * transpose(bones[i.blendindices.x])[2].xyz + i.texcoord.w * transpose(bones[i.blendindices.x])[3].xyz) + i.blendweight.y * (i.texcoord.x * transpose(bones[i.blendindices.y])[0].xyz + i.texcoord.y * transpose(bones[i.blendindices.y])[1].xyz + i.texcoord.z * transpose(bones[i.blendindices.y])[2].xyz + i.texcoord.w * transpose(bones[i.blendindices.y])[3].xyz), 1);
}
