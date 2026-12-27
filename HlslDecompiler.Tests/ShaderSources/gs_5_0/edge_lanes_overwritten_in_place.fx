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

	float2 t0 = i[2].sv_position.xy / i[2].sv_position.w;
	float2 t1 = i[1].sv_position.xy / i[1].sv_position.w;
	float2 t2 = i[0].sv_position.xy / i[0].sv_position.w * viewport;
	float2 t3 = t0 * viewport - t2;
	float2 t4 = t1 * viewport - t2;
	float t5 = t3.x * t4.y - t3.y * t4.x;
	float t6 = abs(t5) / length(t4);
	o.sv_position = i[0].sv_position;
	o.distance = float3(abs(t5) / distance(t0 * viewport, t1 * viewport), 0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.distance = float3(0, abs(t5) / length(t3), 0);
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.distance = float3(0, 0, t6);
	stream.Append(o);
}
