tbuffer tb : register(t0)
{
	float4x4 boneMats[16];
	float4 tint;
};

struct VS_IN
{
	float3 position : POSITION;
	uint2 blendindices : BLENDINDICES;
	float2 blendweight : BLENDWEIGHT;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	o.sv_position = mul(float4(i.position, 1), boneMats[i.blendindices.x]) * i.blendweight.x + mul(float4(i.position, 1), boneMats[i.blendindices.y]) * i.blendweight.y;
	o.color = tint;

	return o;
}
