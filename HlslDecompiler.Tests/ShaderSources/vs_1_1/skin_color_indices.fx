float4x3 bones[20];
float4x4 viewProj;

struct VS_IN
{
	float4 position : POSITION;
	float4 blendweight : BLENDWEIGHT;
	float4 blendindices : BLENDINDICES;
};

float4 main(VS_IN i) : POSITION
{
	int4 blendindices = D3DCOLORtoUBYTE4(i.blendindices);
	float3 t0 = (1 - i.blendweight.x) * mul(i.position, bones[blendindices.y]) + i.blendweight.x * mul(i.position, bones[blendindices.x]);
	return mul(float4(t0, 1), viewProj);
}
