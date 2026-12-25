cbuffer C : register(b0)
{
	float4x4 view;
	float4x4 proj;
	float size;
};

struct GS_IN
{
	float3 position : POSITION;
	float texcoord : TEXCOORD;
	uint texcoord1 : TEXCOORD1;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float4 t0 = mul(float4(i[0].position, 1), view);
	float3 t1 = float3(-sin(i[0].texcoord), cos(i[0].texcoord), sin(i[0].texcoord));
	float2 t2 = (-t1.yx - t1.zy) * size + t0.xy;
	o.sv_position = mul(float4(t2, t0.zw), proj);
	o.texcoord = 0;
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	float2 t3 = (-1 * t1.yx + 1 * t1.zy) * size + t0.xy;
	o.sv_position = mul(float4(t3, t0.zw), proj);
	o.texcoord = float2(0, 1);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	float2 t4 = (-1 * t1.zy + 1 * t1.yx) * size + t0.xy;
	o.sv_position = mul(float4(t4, t0.zw), proj);
	o.texcoord = float2(1, 0);
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
	o.sv_position = mul(float4((t1.yx + t1.zy) * size + t0.xy, t0.zw), proj);
	o.texcoord = 1;
	o.sv_rendertargetarrayindex = i[0].texcoord1;
	stream.Append(o);
}
