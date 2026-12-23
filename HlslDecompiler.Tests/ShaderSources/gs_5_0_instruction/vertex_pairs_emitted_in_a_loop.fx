cbuffer C : register(b0)
{
	float len;
};

struct GS_IN
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

[maxvertexcount(6)]
void main(triangle GS_IN i[3], inout LineStream<GS_OUT> stream)
{
	GS_OUT o;

	float3 r0;
	o.sv_position = i[0].sv_position;
	o.normal = i[0].normal.xyz;
	stream.Append(o);
	r0 = i[0].normal.xyz * len + i[0].sv_position.xyz;
	o.sv_position.xyz = r0.xyz;
	o.sv_position.w = i[0].sv_position.w;
	o.normal = i[0].normal.xyz;
	stream.Append(o);
	stream.RestartStrip();
	o.sv_position = i[1].sv_position;
	o.normal = i[1].normal.xyz;
	stream.Append(o);
	r0 = i[1].normal.xyz * len + i[1].sv_position.xyz;
	o.sv_position.xyz = r0.xyz;
	o.sv_position.w = i[1].sv_position.w;
	o.normal = i[1].normal.xyz;
	stream.Append(o);
	stream.RestartStrip();
	o.sv_position = i[2].sv_position;
	o.normal = i[2].normal.xyz;
	stream.Append(o);
	r0 = i[2].normal.xyz * len + i[2].sv_position.xyz;
	o.sv_position.xyz = r0.xyz;
	o.sv_position.w = i[2].sv_position.w;
	o.normal = i[2].normal.xyz;
	stream.Append(o);
	stream.RestartStrip();
}
