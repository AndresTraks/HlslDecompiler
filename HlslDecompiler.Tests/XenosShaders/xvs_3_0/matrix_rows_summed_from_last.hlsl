row_major float4x4 transform : register(c40);

struct VS_IN
{
	float3 position : POSITION;
	float3 position1 : POSITION1;
	float4 texcoord : TEXCOORD;
};

float4 main(VS_IN i) : POSITION
{
	return mul(float4(i.position + i.position1, 1 + i.texcoord.w), transform);
}
