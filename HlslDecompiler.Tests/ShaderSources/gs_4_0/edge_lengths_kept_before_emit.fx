cbuffer C : register(b0)
{
	float2 viewport;
};

struct GS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float2 t0 = i[1].sv_position.xy * viewport / i[1].sv_position.w;
	float2 t1 = i[2].sv_position.xy * viewport / i[2].sv_position.w;
	float4 t2 = float4(t0, t1) - i[0].sv_position.xyxy * viewport.xyxy / i[0].sv_position.w;
	float t3 = t2.y * t2.z - t2.x * t2.w;
	float2 t4 = abs(t3) / float2(length(t2.xy), length(t2.zw));
	o.sv_position = i[0].sv_position;
	o.texcoord = i[0].texcoord;
	o.texcoord1 = float3(abs(t3) / distance(t1, t0), 0, 0);
	stream.Append(o);
	o.sv_position = i[1].sv_position;
	o.texcoord = i[1].texcoord;
	o.texcoord1 = float3(0, t4.y, 0);
	stream.Append(o);
	o.sv_position = i[2].sv_position;
	o.texcoord = i[2].texcoord;
	o.texcoord1 = float3(0, 0, t4.x);
	stream.Append(o);
}
