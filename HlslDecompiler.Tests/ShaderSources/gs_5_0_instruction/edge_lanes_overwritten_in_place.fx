cbuffer Scene : register(b0)
{
	float2 viewport;
	float width;
};

struct GS_IN
{
	float4 sv_position : SV_Position;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float3 distance : DISTANCE;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 r0;
	float4 r1;
	o.sv_position = i[0].sv_position;
	r0.xy = i[1].sv_position.xy / i[1].sv_position.ww;
	r0.zw = r0.xy * viewport.xy;
	r1.xy = i[2].sv_position.xy / i[2].sv_position.ww;
	r0.zw = r1.xy * viewport.xy + -(r0.zw);
	r0.z = dot(r0.zw, r0.zw);
	r1.zw = i[0].sv_position.xy / i[0].sv_position.ww;
	r1.zw = r1.zw * viewport.xy;
	r1.xy = r1.xy * viewport.xy + -(r1.zw);
	r0.xy = r0.xy * viewport.xy + -(r1.zw);
	r0.w = r0.x * r1.y;
	r0.w = r1.x * r0.y + -(r0.w);
	r1.x = dot(r1.xy, r1.xy);
	r1.x = sqrt(r1.x);
	r1.x = abs(r0.w) / r1.x;
	r0.x = dot(r0.xy, r0.xy);
	r0.xz = sqrt(r0.xz);
	r0.xy = abs(r0.ww) / r0.xz;
	o.distance.x = r0.y;
	o.distance.yz = float2(0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.distance.xz = float2(0, 0);
	o.distance.y = r1.x;
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.distance.xy = float2(0, 0);
	o.distance.z = r0.x;
	stream.Append(o);
}
