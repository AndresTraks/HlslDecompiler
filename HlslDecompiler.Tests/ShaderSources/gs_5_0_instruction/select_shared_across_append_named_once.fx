cbuffer C : register(b0)
{
	float4x4 viewProj;
	float size;
};

struct GS_IN
{
	float3 position : POSITION;
	float4 color : COLOR;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
};

[maxvertexcount(2)]
void main(point GS_IN i[1], uint sv_primitiveid : SV_PrimitiveID, inout LineStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 r0;
	float4 r1;
	float r2;
	r0.xzw = float3(0, 0, 1);
	r0.y = size;
	r0.xyz = (sv_primitiveid != 0) ? r0.xyz : r0.yzz;
	r1.xyz = -(r0.xyz) + i[0].position.xyz;
	r0.xyz = r0.xyz + i[0].position.xyz;
	r1.w = 1;
	r2 = dot(r1, transpose(viewProj)[0]);
	o.sv_position.x = r2.x;
	r2 = dot(r1, transpose(viewProj)[1]);
	o.sv_position.y = r2.x;
	r2 = dot(r1, transpose(viewProj)[2]);
	r1.x = dot(r1, transpose(viewProj)[3]);
	o.sv_position.z = r2.x;
	o.sv_position.w = r1.x;
	o.color = i[0].color;
	stream.Append(o);
	r1.x = dot(r0, transpose(viewProj)[0]);
	o.sv_position.x = r1.x;
	r1.x = dot(r0, transpose(viewProj)[1]);
	o.sv_position.y = r1.x;
	r1.x = dot(r0, transpose(viewProj)[2]);
	r0.x = dot(r0, transpose(viewProj)[3]);
	o.sv_position.z = r1.x;
	o.sv_position.w = r0.x;
	o.color = i[0].color;
	stream.Append(o);
}
