float4x4 gWorldViewInverse;

struct VS_IN
{
	float4 position : POSITION;
	float4 texcoord : TEXCOORD;
};

float4 main(VS_IN i) : POSITION
{
	return float4(dot(mul(i.texcoord, (float4x3)gWorldViewInverse), float3(gWorldViewInverse[3][0], gWorldViewInverse[3][1], gWorldViewInverse[3][2]) - mul(float4(i.position.xyz, 1), (float4x3)gWorldViewInverse)), 0, 0, 0);
}
