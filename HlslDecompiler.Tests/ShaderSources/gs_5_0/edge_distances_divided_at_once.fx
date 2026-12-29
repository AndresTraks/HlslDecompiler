cbuffer cb : register(b0)
{
	float2 viewport;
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
	float3 texcoord : TEXCOORD;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float2 t0 = i[2].sv_position.xy * viewport / i[2].sv_position.w;
	float2 t1 = i[1].sv_position.xy * viewport / i[1].sv_position.w;
	float4 t2 = float4(t1, t0) - i[0].sv_position.xyxy * viewport.xyxy / i[0].sv_position.w;
	float t3 = t2.y * t2.z - t2.x * t2.w;
	float3 t4 = abs(t3) / float3(distance(t0, t1), length(t2.zw), length(t2.xy));
	o.sv_position = i[0].sv_position;
	o.normal = i[0].normal;
	o.texcoord = float3(t4.x, 0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.normal = i[1].normal;
	o.texcoord = float3(0, t4.y, 0);
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.normal = i[2].normal;
	o.texcoord = float3(0, 0, t4.z);
	stream.Append(o);
}
