cbuffer c : register(b0)
{
	float4 a;
	float4 b;
};

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return texcoord + float4((a.x < texcoord.x) != (texcoord.x < b.x), (a.y < texcoord.y) != (texcoord.y < b.y), (a.z < texcoord.z) != (texcoord.z < b.z), (a.w < texcoord.w ? -1 : 0) != -1);
}
