float4x4 wvp : register(c0);
float4 bones[72] : register(c4);

struct VS_IN
{
	float4 position : POSITION;
	float4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	int4 blendindices = D3DCOLORtoUBYTE4(i.blendindices);
	float3 t0 = i.blendweight.x * float3(dot(bones[blendindices.x * 3], i.position), dot(bones[blendindices.x * 3 + 1], i.position), dot(bones[blendindices.x * 3 + 2], i.position)) + i.blendweight.y * float3(dot(bones[blendindices.y * 3], i.position), dot(bones[blendindices.y * 3 + 1], i.position), dot(bones[blendindices.y * 3 + 2], i.position));
	o.position = mul(float4(t0, 1), wvp);
	o.texcoord = i.texcoord.xy;

	return o;
}
