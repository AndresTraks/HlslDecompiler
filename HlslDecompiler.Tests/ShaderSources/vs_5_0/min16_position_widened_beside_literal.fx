cbuffer C : register(b0)
{
	float4x4 m;
};

struct VS_IN
{
	min16float3 position : POSITION;
	min16int index : INDEX;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	min16float3 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	o.sv_position = mul(float4((float3)i.position, 1), m);
	o.color = i.position * (min16float)(i.index + 1);

	return o;
}
