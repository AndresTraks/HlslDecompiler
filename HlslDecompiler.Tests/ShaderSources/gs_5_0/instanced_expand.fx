struct GS_IN
{
	float4 sv_position : SV_Position;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(3)]
[instance(4)]
void main(triangle GS_IN i[3], uint sv_gsinstanceid : SV_GSInstanceID, inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		o.sv_position = i[j].sv_position;
		o.sv_rendertargetarrayindex = sv_gsinstanceid;
		stream.Append(o);
	}
}
