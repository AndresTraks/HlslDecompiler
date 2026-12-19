struct PS_IN
{
	centroid half4 texcoord : TEXCOORD;
	centroid half texcoord2 : TEXCOORD2;
};

half4 main(PS_IN i) : COLOR
{
	return i.texcoord2 + saturate(i.texcoord);
}
