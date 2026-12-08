using System;

namespace twSharp.text
{
    /// <summary>
    /// Interface for a text element to which other objects can be added.
    /// </summary>
    /// <seealso cref="T:twSharp.text.Phrase"/>
    /// <seealso cref="T:twSharp.text.Paragraph"/>
    /// <seealso cref="T:twSharp.text.Section"/>
    /// <seealso cref="T:twSharp.text.ListItem"/>
    /// <seealso cref="T:twSharp.text.Chapter"/>
    /// <seealso cref="T:twSharp.text.Anchor"/>
    /// <seealso cref="T:twSharp.text.Cell"/>
    public interface ITextElementArray : IElement
    {
        /// <summary>
        /// Adds an object to the TextElementArray.
        /// </summary>
        /// <param name="o">an object that has to be added</param>
        /// <returns>true if the addition succeeded; false otherwise</returns>
        bool Add(Object o);
    }
}
