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

	min16float4 r0;
	int r1;
	r0.xyz = i.position.xyz;
	r0.w = 1;
	o.sv_position.x = dot((float4)(r0), transpose(m)[0]);
	o.sv_position.y = dot((float4)(r0), transpose(m)[1]);
	o.sv_position.z = dot((float4)(r0), transpose(m)[2]);
	o.sv_position.w = dot((float4)(r0), transpose(m)[3]);
	r1 = i.index + 1;
	r0.x = (float)r1.x;
	o.color = r0.xxx * i.position.xyz;

	return o;
}
