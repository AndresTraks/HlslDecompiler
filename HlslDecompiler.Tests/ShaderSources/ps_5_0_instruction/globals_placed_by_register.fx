float2 offset : register(c0);
float bias : register(c1);
float scale : register(c2);

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	o.xy = sv_position.xy * scale + offset.xy;
	o.z = bias;
	o.w = 1;

	return o;
}
