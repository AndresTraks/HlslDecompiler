float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	o.x = sin(-(texcoord.x));
	o.y = sin(abs(texcoord.y));
	o.z = cos(-(abs(texcoord.z)));
	o.w = cos(texcoord.w);

	return o;
}
